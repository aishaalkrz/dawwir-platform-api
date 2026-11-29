using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PlatformJobsApi.Data;
using PlatformJobsApi.DTOs.Orders;
using PlatformJobsApi.Models;
using PlatformJobsApi.Repositories;
using PlatformJobsApi.Services.Auth;
using PlatformJobsApi.Services.Interfaces;
using PlatformJobsApi.Services.Realtime;

// JSON SignalR over the framework ClientWebSocket; no additional client dependency.
internal sealed class SecuritySocket : IAsyncDisposable
{
    private readonly ClientWebSocket _socket = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _handshake = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _calls = new();
    private readonly Channel<JsonElement> _events = Channel.CreateUnbounded<JsonElement>();
    private readonly ConcurrentQueue<string> _received = new();
    private Task? _reader;

    public async Task ConnectAsync(Uri address, string token)
    {
        _socket.Options.SetRequestHeader("Authorization", "Bearer " + token);
        await _socket.ConnectAsync(address, _stop.Token);
        _reader = ReadAsync();
        await SendAsync(new { protocol = "json", version = 1 });
        await _handshake.Task.WaitAsync(TimeSpan.FromSeconds(5));
        // Existing harmless method also synchronizes with completion of OnConnectedAsync.
        if (await InvokeAsync("LeaveCompany", 0)) throw new Exception("Notification connection setup failed.");
    }

    private async Task SendAsync(object value)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value) + '\u001e');
        await _socket.SendAsync(bytes.AsMemory(), WebSocketMessageType.Text, true, _stop.Token);
    }

    public async Task<bool> InvokeAsync(string method, int id)
    {
        var key = Guid.NewGuid().ToString("N");
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _calls[key] = completion;
        try
        {
            await SendAsync(new { type = 1, invocationId = key, target = method, arguments = new[] { id } });
            var response = await completion.Task.WaitAsync(TimeSpan.FromSeconds(5));
            return response.TryGetProperty("error", out _);
        }
        finally { _calls.TryRemove(key, out _); }
    }

    public int Count(string method) => _received.Count(m => m == method);
    public async Task EventAsync(string method)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (await _events.Reader.WaitToReadAsync(timeout.Token))
            while (_events.Reader.TryRead(out var message))
                if (message.GetProperty("target").GetString() == method) return;
        throw new Exception("Expected protected notification was not delivered.");
    }
    public Task ClosedAsync() => _closed.Task.WaitAsync(TimeSpan.FromSeconds(7));

    private async Task ReadAsync()
    {
        try
        {
            var buffer = new byte[8192]; var pending = new List<byte>();
            while (!_stop.IsCancellationRequested)
            {
                var result = await _socket.ReceiveAsync(buffer.AsMemory(), _stop.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
                    return;
                }
                foreach (var value in buffer.AsSpan(0, result.Count).ToArray())
                {
                    if (value != 0x1e) { pending.Add(value); continue; }
                    using var json = JsonDocument.Parse(pending.ToArray()); pending.Clear();
                    var message = json.RootElement.Clone();
                    if (!message.TryGetProperty("type", out var type))
                    {
                        if (message.TryGetProperty("error", out _)) throw new Exception("SignalR handshake rejected.");
                        _handshake.TrySetResult(); continue;
                    }
                    if (type.GetInt32() == 1)
                    {
                        _received.Enqueue(message.GetProperty("target").GetString()!);
                        _events.Writer.TryWrite(message);
                    }
                    else if (type.GetInt32() == 3 && _calls.TryGetValue(message.GetProperty("invocationId").GetString()!, out var call))
                        call.TrySetResult(message);
                }
            }
        }
        catch (Exception) { /* Never log transport details, JWTs or notification payloads. */ }
        finally { _closed.TrySetResult(); _events.Writer.TryComplete(); }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel(); _socket.Abort();
        if (_reader != null) await _reader;
        _socket.Dispose(); _stop.Dispose();
    }
}

internal static class SignalRSecurityChecks
{
    public static async Task RunAsync(HttpClient client, PlatformJobsContext db, IServiceProvider services,
        byte[] signingKey, SecurityReadFailureInterceptor failures)
    {
        void Check(bool condition, string label)
        { if (!condition) throw new Exception("FAIL: " + label); Console.WriteLine("PASS DW55: " + label); }
        var address = new UriBuilder(client.BaseAddress!) { Scheme = "ws", Path = "/hubs/notifications" }.Uri;
        var suffix = Guid.NewGuid().ToString("N");
        User Fixture(string label) => new() { FullName = "DW55 " + label, Email = label + suffix + "@example.invalid",
            NationalNumber = "999" + RandomNumberGenerator.GetInt32(10000000, 100000000), IsActive = true,
            NationalStatus = "Not Required", CreatedAt = DateTime.UtcNow,
            PasswordHash = new PasswordHasher<User>().HashPassword(null!, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))) };
        var owner = Fixture("owner"); var foreign = Fixture("foreign"); var seeker = Fixture("seeker"); var hr = Fixture("hr");
        db.Users.AddRange(owner, foreign, seeker, hr);
        var company = new Company { CompanyName = "DW55 " + suffix, Email = suffix + "@example.invalid", CompanyStatus = "Active", SizeRange = "1-10" };
        var otherCompany = new Company { CompanyName = "DW55 other " + suffix, Email = "other" + suffix + "@example.invalid", CompanyStatus = "Active", SizeRange = "1-10" };
        db.Companies.AddRange(company, otherCompany); await db.SaveChangesAsync();
        var roleId = await db.Roles.Where(r => r.RoleName == "Owner" && r.RoleScope == "Company").Select(r => r.RoleId).SingleAsync();
        db.CompanyUsers.AddRange(new CompanyUser { CompanyId = company.CompanyId, UserId = owner.UserId, RoleId = roleId, CreatedAt = DateTime.UtcNow },
            new CompanyUser { CompanyId = otherCompany.CompanyId, UserId = foreign.UserId, RoleId = roleId, CreatedAt = DateTime.UtcNow });
        var hrRoleId = await db.Roles.Where(r => r.RoleName == "HR" && r.RoleScope == "Company").Select(r => r.RoleId).SingleAsync();
        db.CompanyUsers.Add(new CompanyUser { CompanyId = company.CompanyId, UserId = hr.UserId, RoleId = hrRoleId, CreatedAt = DateTime.UtcNow });
        var job = new Job { CompanyId = company.CompanyId, Title = "Synthetic", ExperienceLevel = "Entry", JobType = "Full-time", JobStatus = "Open", EducationLevel = "Synthetic", PostedAt = DateTime.UtcNow };
        db.Jobs.Add(job); await db.SaveChangesAsync();
        var order = new Order { CompanyId = company.CompanyId, JobId = job.JobId, UserId = seeker.UserId, OrderStatus = "Submitted", SubmittedAt = DateTimeOffset.UtcNow };
        db.Orders.Add(order); await db.SaveChangesAsync();
        var notifications = services.GetRequiredService<INotificationService>();
        var delivery = services.GetRequiredService<ProtectedNotificationSender>();
        string Token(User user, int seconds = 300)
        {
            var stamp = db.Users.AsNoTracking().Where(u => u.UserId == user.UserId).Select(u => u.SecurityStamp).Single();
            var claims = new[] { new Claim(System.Security.Claims.ClaimTypes.NameIdentifier, user.UserId.ToString()), new Claim("sub", user.UserId.ToString()),
                new Claim(AccountTokenValidator.StampClaim, stamp.ToString("D")),
                new Claim(ClaimTypes.Role, $"company:{otherCompany.CompanyId}:Owner"), new Claim("company_ids", otherCompany.CompanyId.ToString()) };
            return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("DW52", "DW52", claims,
                expires: DateTime.UtcNow.AddSeconds(seconds), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(signingKey), SecurityAlgorithms.HmacSha256)));
        }
        client.DefaultRequestHeaders.Authorization = null;
        using (var response = await client.PostAsync("/hubs/notifications/negotiate?negotiateVersion=1", null))
            Check(response.StatusCode == HttpStatusCode.Unauthorized, "anonymous SignalR negotiation rejected");
        using (var anonymous = new ClientWebSocket())
        {
            try { await anonymous.ConnectAsync(address, CancellationToken.None); throw new Exception("Anonymous WebSocket accepted."); }
            catch (WebSocketException) { Check(anonymous.State != WebSocketState.Open, "anonymous WebSocket connection rejected"); }
        }
        var ownerToken = Token(owner); var foreignToken = Token(foreign); var seekerToken = Token(seeker);
        await using var ownerSocket = new SecuritySocket(); await ownerSocket.ConnectAsync(address, ownerToken);
        await using var foreignSocket = new SecuritySocket(); await foreignSocket.ConnectAsync(address, foreignToken);
        await using var seekerSocket = new SecuritySocket(); await seekerSocket.ConnectAsync(address, seekerToken);
        await using var hrSocket = new SecuritySocket(); await hrSocket.ConnectAsync(address, Token(hr));
        Check(await hrSocket.InvokeAsync("JoinCompany", company.CompanyId), "HR company notification permissions are not expanded");
        Check(!await ownerSocket.InvokeAsync("JoinCompany", company.CompanyId), "current Owner company subscription accepted");
        Check(await ownerSocket.InvokeAsync("JoinCompany", otherCompany.CompanyId), "cross-company subscription rejected");
        Check(await seekerSocket.InvokeAsync("JoinCompany", company.CompanyId), "job seeker company subscription rejected");
        Check(await foreignSocket.InvokeAsync("JoinCompany", company.CompanyId), "foreign Owner company subscription rejected");
        Check(await seekerSocket.InvokeAsync("JoinUser", owner.UserId), "client cannot subscribe to another personal notification group");
        await notifications.NotifyJobAppliedAsync(order, seeker.UserId); await ownerSocket.EventAsync("NewOrderSubmitted");
        await Task.Delay(150);
        Check(foreignSocket.Count("NewOrderSubmitted") == 0 && seekerSocket.Count("NewOrderSubmitted") == 0 && hrSocket.Count("NewOrderSubmitted") == 0, "company notification isolated from foreign Owner, job seeker and HR");
        await notifications.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, owner.UserId);
        await seekerSocket.EventAsync("OrderUnderReview"); await Task.Delay(150);
        Check(ownerSocket.Count("OrderUnderReview") == 0 && foreignSocket.Count("OrderUnderReview") == 0, "personal notification delivered only to its account");
        await services.GetRequiredService<IRealtimeNotifier>().NotifyUnderReview(seeker.UserId, order.OrderId, null);
        await seekerSocket.EventAsync("OrderUnderReview"); Check(true, "alternate existing notification sender uses guarded delivery");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", seekerToken);
        using (var response = await client.GetAsync("/api/notifications")) Check(response.IsSuccessStatusCode, "existing personal notification REST endpoint preserved");

        var personalId = await db.Notifications.Where(n => n.UserId == seeker.UserId && n.OrderId == order.OrderId).OrderByDescending(n => n.NotificationId).Select(n => n.NotificationId).FirstAsync();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", foreignToken);
        using (var response = await client.GetAsync($"/api/notifications/{personalId}")) Check(response.StatusCode == HttpStatusCode.NotFound, "REST notification ownership still denies another account");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", seekerToken);
        using (var response = await client.PutAsync($"/api/notifications/{personalId}/read", null)) Check(response.StatusCode == HttpStatusCode.NoContent, "REST owner can still mark own notification read");

        var ownerEvents = ownerSocket.Count("NewOrderSubmitted");
        await db.CompanyUsers.Where(c => c.UserId == owner.UserId && c.CompanyId == company.CompanyId).ExecuteDeleteAsync();
        await notifications.NotifyJobAppliedAsync(order, seeker.UserId); await ownerSocket.ClosedAsync();
        Check(ownerSocket.Count("NewOrderSubmitted") == ownerEvents, "removed membership receives no further company notification on existing connection");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", seekerToken);
        using (var response = await client.PostAsJsonAsync("/api/auth/deactivate", new { reason = "Synthetic SignalR deactivation" }))
            Check(response.IsSuccessStatusCode, "fixture account deactivated through existing endpoint");
        var seekerEvents = seekerSocket.Count("OrderUnderReview");
        await notifications.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, foreign.UserId); await seekerSocket.ClosedAsync();
        Check(seekerSocket.Count("OrderUnderReview") == seekerEvents, "deactivated account receives no further personal notification on existing connection");
        await services.GetRequiredService<PlatformJobsApi.Repositories.Interfaces.IAdminUserRepository>().ActivateAsync(seeker.UserId, default);
        await using var resetSocket = new SecuritySocket(); await resetSocket.ConnectAsync(address, Token(seeker));
        var reset = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        db.PasswordResetTokens.Add(new PasswordResetToken { UserId = seeker.UserId, Token = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(reset))), ExpiresAt = DateTime.UtcNow.AddMinutes(5) });
        await db.SaveChangesAsync();
        using (var response = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = reset, newPassword = "Aa1!" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) }))
            Check(response.IsSuccessStatusCode, "real password reset revokes existing socket session stamp");
        await notifications.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, foreign.UserId); await resetSocket.ClosedAsync();
        Check(resetSocket.Count("OrderUnderReview") == 0, "password-reset session receives no further notification on existing connection");

        await using var expiringSocket = new SecuritySocket(); await expiringSocket.ConnectAsync(address, Token(seeker, 3));
        await notifications.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, foreign.UserId); await expiringSocket.EventAsync("OrderUnderReview");
        var beforeExpiry = expiringSocket.Count("OrderUnderReview"); await expiringSocket.ClosedAsync();
        await notifications.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, foreign.UserId);
        Check(expiringSocket.Count("OrderUnderReview") == beforeExpiry, "token expiration closes existing connection and prevents subsequent delivery");

        failures.FailTable = "CompanyUsers";
        try { await delivery.SendCompanyAsync(otherCompany.CompanyId, "NewOrderSubmitted", new { synthetic = true }); }
        finally { failures.FailTable = null; }
        await foreignSocket.ClosedAsync(); Check(foreignSocket.Count("NewOrderSubmitted") == 0, "company authorization read failure fails closed for live connection");
        await using var failedSocket = new SecuritySocket(); await failedSocket.ConnectAsync(address, Token(seeker));
        failures.FailTable = "Users";
        try { await delivery.SendUserAsync(seeker.UserId, "OrderUnderReview", new { synthetic = true }); }
        finally { failures.FailTable = null; }
        await failedSocket.ClosedAsync(); Check(failedSocket.Count("OrderUnderReview") == 0, "account authorization read failure fails closed for live connection");
        await using var recovered = new SecuritySocket(); await recovered.ConnectAsync(address, Token(seeker));
        await notifications.NotifyApplicationStatusChangedAsync(order, OrderStatuses.UnderReview, foreign.UserId); await recovered.EventAsync("OrderUnderReview");
        Check(true, "fresh valid connection retains legitimate notification delivery");
        Console.WriteLine("ALL DW-5.5 LIVE SIGNALR CHECKS PASSED");
    }
}
