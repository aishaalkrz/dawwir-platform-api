using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlatformJobsApi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Companies",
                columns: table => new
                {
                    company_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    company_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    industry = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    address_city = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    address_state = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    address_country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    website = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    logo_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    size_range = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    founded_year = table.Column<int>(type: "int", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    company_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "Active")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Companie__3E26723598AE5BA3", x => x.company_id);
                });

            migrationBuilder.CreateTable(
                name: "JobCategories",
                columns: table => new
                {
                    category_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    category_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__JobCateg__D54EE9B41198C8E7", x => x.category_id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    role_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    role_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    role_scope = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Roles__760965CC450EC046", x => x.role_id);
                });

            migrationBuilder.CreateTable(
                name: "Skills",
                columns: table => new
                {
                    skill_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    skill_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Skills__FBBA8379F8B0D0D4", x => x.skill_id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    national_number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    full_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    password_hash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    national_status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Not Required"),
                    is_active = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    deactivated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deactivate_reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Users__B9BE370FA4498350", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "Jobs",
                columns: table => new
                {
                    job_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    company_id = table.Column<int>(type: "int", nullable: false),
                    title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    salary_min = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    salary_max = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    posted_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    job_deadline = table.Column<DateTime>(type: "datetime2", nullable: true),
                    languages_required = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    location_city = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    location_state = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    location_country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    is_remote = table.Column<bool>(type: "bit", nullable: false),
                    experience_level = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Any"),
                    benefits = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    job_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    job_status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    education_level = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Jobs__6E32B6A5B91AB466", x => x.job_id);
                    table.UniqueConstraint("AK_Jobs_JobId_CompanyId", x => new { x.job_id, x.company_id });
                    table.ForeignKey(
                        name: "FK__Jobs__company_id__619B8048",
                        column: x => x.company_id,
                        principalTable: "Companies",
                        principalColumn: "company_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanyReviews",
                columns: table => new
                {
                    review_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    company_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    rating = table.Column<int>(type: "int", nullable: true),
                    review_text = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CompanyR__60883D9067737210", x => x.review_id);
                    table.ForeignKey(
                        name: "FK__CompanyRe__compa__4D94879B",
                        column: x => x.company_id,
                        principalTable: "Companies",
                        principalColumn: "company_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__CompanyRe__user___4E88ABD4",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanyUsers",
                columns: table => new
                {
                    company_user_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    company_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__CompanyU__561DCB510C54986D", x => x.company_user_id);
                    table.ForeignKey(
                        name: "FK_CompanyUsers_Companies",
                        column: x => x.company_id,
                        principalTable: "Companies",
                        principalColumn: "company_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyUsers_Roles",
                        column: x => x.role_id,
                        principalTable: "Roles",
                        principalColumn: "role_id");
                    table.ForeignKey(
                        name: "FK_CompanyUsers_Users",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    notification_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    notification_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    is_read = table.Column<bool>(type: "bit", nullable: false),
                    sent_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    ActorUserId = table.Column<int>(type: "int", nullable: true),
                    ActorName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    JobId = table.Column<int>(type: "int", nullable: true),
                    JobTitle = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OrderId = table.Column<int>(type: "int", nullable: true),
                    CompanyId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__Notifica__E059842F6A70F694", x => x.notification_id);
                    table.ForeignKey(
                        name: "FK__Notificat__user___08B54D69",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PasswordResetTokens",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Token = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PasswordResetTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PasswordResetTokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLanguages",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    language = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UserLang__2744ED5242FCC231", x => new { x.user_id, x.language });
                    table.ForeignKey(
                        name: "FK__UserLangu__user___03F0984C",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                columns: table => new
                {
                    profile_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                    gender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    bio = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    linkedin_url = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    github_url = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    profile_photo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    address_city = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    address_state = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    address_country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    employment_status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Not Set"),
                    education_level = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    education_field = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    resume_path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    resume_uploaded_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    latitude = table.Column<double>(type: "float", nullable: true),
                    longitude = table.Column<double>(type: "float", nullable: true),
                    salary_min = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UserProf__AEBB701FDB4B6A55", x => x.profile_id);
                    table.ForeignKey(
                        name: "FK__UserProfi__user___44FF419A",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    assigned_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    revoked_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UserRole__6EDEA153FA53D7E2", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "FK__UserRoles__role___72C60C4A",
                        column: x => x.role_id,
                        principalTable: "Roles",
                        principalColumn: "role_id");
                    table.ForeignKey(
                        name: "FK__UserRoles__user___71D1E811",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsersAudit",
                columns: table => new
                {
                    audit_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: true),
                    action = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ip_address = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    session_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    occurred_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UsersAud__5AF33E337E8CA838", x => x.audit_id);
                    table.ForeignKey(
                        name: "FK__UsersAudi__user___0C85DE4D",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "UserSkills",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    skill_id = table.Column<int>(type: "int", nullable: false),
                    proficiency = table.Column<int>(type: "int", nullable: false),
                    years_experience = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__UserSkil__36059F38C3490022", x => new { x.user_id, x.skill_id });
                    table.ForeignKey(
                        name: "FK__UserSkill__skill__7B5B524B",
                        column: x => x.skill_id,
                        principalTable: "Skills",
                        principalColumn: "skill_id");
                    table.ForeignKey(
                        name: "FK__UserSkill__user___7A672E12",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobJobCategories",
                columns: table => new
                {
                    job_id = table.Column<int>(type: "int", nullable: false),
                    category_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__JobJobCa__3366583E4ECFF396", x => new { x.job_id, x.category_id });
                    table.ForeignKey(
                        name: "FK__JobJobCat__categ__68487DD7",
                        column: x => x.category_id,
                        principalTable: "JobCategories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__JobJobCat__job_i__6754599E",
                        column: x => x.job_id,
                        principalTable: "Jobs",
                        principalColumn: "job_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSkills",
                columns: table => new
                {
                    job_id = table.Column<int>(type: "int", nullable: false),
                    skill_id = table.Column<int>(type: "int", nullable: false),
                    required_proficiency = table.Column<int>(type: "int", nullable: false),
                    is_mandatory = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK__JobSkill__E1891E9273656A57", x => new { x.job_id, x.skill_id });
                    table.ForeignKey(
                        name: "FK__JobSkills__job_i__00200768",
                        column: x => x.job_id,
                        principalTable: "Jobs",
                        principalColumn: "job_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK__JobSkills__skill__01142BA1",
                        column: x => x.skill_id,
                        principalTable: "Skills",
                        principalColumn: "skill_id");
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                columns: table => new
                {
                    order_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    job_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    company_id = table.Column<int>(type: "int", nullable: false),
                    resume_path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    submitted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "(sysutcdatetime())"),
                    order_status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CoverLetter = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    interview_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    hired_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    hired_for_job_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.order_id);
                    table.ForeignKey(
                        name: "FK_Orders_HiredForJob",
                        column: x => x.hired_for_job_id,
                        principalTable: "Jobs",
                        principalColumn: "job_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Orders_Jobs_JobId_CompanyId",
                        columns: x => new { x.job_id, x.company_id },
                        principalTable: "Jobs",
                        principalColumns: new[] { "job_id", "company_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Orders_Users_UserId",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserSavedJobs",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    job_id = table.Column<int>(type: "int", nullable: false),
                    saved_at = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "(sysutcdatetime())")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSavedJobs", x => new { x.user_id, x.job_id });
                    table.ForeignKey(
                        name: "FK_UserSavedJobs_Jobs",
                        column: x => x.job_id,
                        principalTable: "Jobs",
                        principalColumn: "job_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserSavedJobs_Users",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Status_Name",
                table: "Companies",
                columns: new[] { "company_status", "company_name" });

            migrationBuilder.CreateIndex(
                name: "UQ__Companie__6D1B87CB6C19B83F",
                table: "Companies",
                column: "company_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyReviews_company_id",
                table: "CompanyReviews",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyReviews_user_id",
                table: "CompanyReviews",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyUsers_company_id",
                table: "CompanyUsers",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyUsers_role_id",
                table: "CompanyUsers",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyUsers_user_id",
                table: "CompanyUsers",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "UQ__JobCateg__5189E255EC404D0B",
                table: "JobCategories",
                column: "category_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobJobCategories_category_id",
                table: "JobJobCategories",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_company_id",
                table: "Jobs",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status_PostedAt",
                table: "Jobs",
                columns: new[] { "job_status", "posted_at" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSkills_skill_id",
                table: "JobSkills",
                column: "skill_id");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_user_id",
                table: "Notifications",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CompanyId",
                table: "Orders",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_hired_for_job_id",
                table: "Orders",
                column: "hired_for_job_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_job_id_company_id",
                table: "Orders",
                columns: new[] { "job_id", "company_id" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_Submitted",
                table: "Orders",
                columns: new[] { "order_status", "submitted_at" });

            migrationBuilder.CreateIndex(
                name: "UX_Orders_User_Job",
                table: "Orders",
                columns: new[] { "user_id", "job_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PasswordResetTokens_UserId",
                table: "PasswordResetTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ__Roles__783254B1FE68CB11",
                table: "Roles",
                column: "role_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__Skills__73C038ADFB09AE79",
                table: "Skills",
                column: "skill_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__UserProf__B9BE370EE5E6F1B9",
                table: "UserProfiles",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_role_id",
                table: "UserRoles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_Users_IsActive_DeactivatedAt",
                table: "Users",
                columns: new[] { "is_active", "deactivated_at" });

            migrationBuilder.CreateIndex(
                name: "UQ__Users__4449273AE9CFE598",
                table: "Users",
                column: "national_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ__Users__AB6E61645DBEE2AF",
                table: "Users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsersAudit_user_id",
                table: "UsersAudit",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_UserSavedJobs_job_id",
                table: "UserSavedJobs",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "IX_UserSkills_skill_id",
                table: "UserSkills",
                column: "skill_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanyReviews");

            migrationBuilder.DropTable(
                name: "CompanyUsers");

            migrationBuilder.DropTable(
                name: "JobJobCategories");

            migrationBuilder.DropTable(
                name: "JobSkills");

            migrationBuilder.DropTable(
                name: "Notifications");

            migrationBuilder.DropTable(
                name: "Orders");

            migrationBuilder.DropTable(
                name: "PasswordResetTokens");

            migrationBuilder.DropTable(
                name: "UserLanguages");

            migrationBuilder.DropTable(
                name: "UserProfiles");

            migrationBuilder.DropTable(
                name: "UserRoles");

            migrationBuilder.DropTable(
                name: "UsersAudit");

            migrationBuilder.DropTable(
                name: "UserSavedJobs");

            migrationBuilder.DropTable(
                name: "UserSkills");

            migrationBuilder.DropTable(
                name: "JobCategories");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Jobs");

            migrationBuilder.DropTable(
                name: "Skills");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Companies");
        }
    }
}
