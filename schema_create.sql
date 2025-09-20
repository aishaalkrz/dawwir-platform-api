CREATE TABLE [Companies] (
    [company_id] int NOT NULL IDENTITY,
    [company_name] nvarchar(255) NOT NULL,
    [industry] nvarchar(255) NULL,
    [address_city] nvarchar(100) NULL,
    [address_state] nvarchar(100) NULL,
    [address_country] nvarchar(100) NULL,
    [email] nvarchar(255) NOT NULL,
    [phone] nvarchar(50) NULL,
    [website] nvarchar(255) NULL,
    [logo_url] nvarchar(500) NULL,
    [size_range] nvarchar(100) NOT NULL,
    [founded_year] int NULL,
    [description] nvarchar(max) NULL,
    CONSTRAINT [PK__Companie__3E26723598AE5BA3] PRIMARY KEY ([company_id])
);
GO


CREATE TABLE [JobCategories] (
    [category_id] int NOT NULL IDENTITY,
    [category_name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK__JobCateg__D54EE9B41198C8E7] PRIMARY KEY ([category_id])
);
GO


CREATE TABLE [Roles] (
    [role_id] int NOT NULL IDENTITY,
    [role_name] nvarchar(100) NOT NULL,
    [role_scope] nvarchar(50) NOT NULL,
    CONSTRAINT [PK__Roles__760965CC450EC046] PRIMARY KEY ([role_id])
);
GO


CREATE TABLE [Skills] (
    [skill_id] int NOT NULL IDENTITY,
    [skill_name] nvarchar(255) NOT NULL,
    CONSTRAINT [PK__Skills__FBBA8379F8B0D0D4] PRIMARY KEY ([skill_id])
);
GO


CREATE TABLE [Users] (
    [user_id] int NOT NULL IDENTITY,
    [national_number] nvarchar(20) NOT NULL,
    [full_name] nvarchar(255) NOT NULL,
    [email] nvarchar(255) NOT NULL,
    [password_hash] nvarchar(255) NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    [national_status] nvarchar(50) NOT NULL DEFAULT N'Not Required',
    [is_active] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK__Users__B9BE370FA4498350] PRIMARY KEY ([user_id])
);
GO


CREATE TABLE [Jobs] (
    [job_id] int NOT NULL IDENTITY,
    [company_id] int NOT NULL,
    [title] nvarchar(255) NOT NULL,
    [salary_min] decimal(12,2) NULL,
    [salary_max] decimal(12,2) NULL,
    [posted_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    [job_deadline] datetime2 NULL,
    [languages_required] nvarchar(255) NULL,
    [location_city] nvarchar(100) NULL,
    [location_state] nvarchar(100) NULL,
    [location_country] nvarchar(100) NULL,
    [is_remote] bit NOT NULL,
    [experience_level] nvarchar(50) NOT NULL DEFAULT N'Any',
    [benefits] nvarchar(max) NULL,
    [description] nvarchar(max) NULL,
    [job_type] nvarchar(50) NOT NULL,
    [job_status] nvarchar(50) NOT NULL,
    [education_level] nvarchar(50) NOT NULL,
    CONSTRAINT [PK__Jobs__6E32B6A5B91AB466] PRIMARY KEY ([job_id]),
    CONSTRAINT [FK__Jobs__company_id__619B8048] FOREIGN KEY ([company_id]) REFERENCES [Companies] ([company_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [CompanyReviews] (
    [review_id] int NOT NULL IDENTITY,
    [company_id] int NOT NULL,
    [user_id] int NOT NULL,
    [rating] int NULL,
    [review_text] nvarchar(max) NULL,
    [created_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK__CompanyR__60883D9067737210] PRIMARY KEY ([review_id]),
    CONSTRAINT [FK__CompanyRe__compa__4D94879B] FOREIGN KEY ([company_id]) REFERENCES [Companies] ([company_id]) ON DELETE CASCADE,
    CONSTRAINT [FK__CompanyRe__user___4E88ABD4] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [CompanyUsers] (
    [company_user_id] int NOT NULL IDENTITY,
    [company_id] int NOT NULL,
    [user_id] int NOT NULL,
    [role_id] int NOT NULL,
    [created_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK__CompanyU__561DCB510C54986D] PRIMARY KEY ([company_user_id]),
    CONSTRAINT [FK_CompanyUsers_Companies] FOREIGN KEY ([company_id]) REFERENCES [Companies] ([company_id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CompanyUsers_Roles] FOREIGN KEY ([role_id]) REFERENCES [Roles] ([role_id]),
    CONSTRAINT [FK_CompanyUsers_Users] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Notifications] (
    [notification_id] int NOT NULL IDENTITY,
    [user_id] int NOT NULL,
    [notification_type] nvarchar(50) NOT NULL,
    [message] nvarchar(max) NOT NULL,
    [is_read] bit NOT NULL,
    [sent_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK__Notifica__E059842F6A70F694] PRIMARY KEY ([notification_id]),
    CONSTRAINT [FK__Notificat__user___08B54D69] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [UserLanguages] (
    [user_id] int NOT NULL,
    [language] nvarchar(100) NOT NULL,
    CONSTRAINT [PK__UserLang__2744ED5242FCC231] PRIMARY KEY ([user_id], [language]),
    CONSTRAINT [FK__UserLangu__user___03F0984C] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [UserProfiles] (
    [profile_id] int NOT NULL IDENTITY,
    [user_id] int NOT NULL,
    [date_of_birth] date NULL,
    [gender] nvarchar(20) NULL,
    [bio] nvarchar(max) NULL,
    [linkedin_url] nvarchar(255) NULL,
    [github_url] nvarchar(255) NULL,
    [profile_photo] nvarchar(500) NULL,
    [address_city] nvarchar(100) NULL,
    [address_state] nvarchar(100) NULL,
    [address_country] nvarchar(100) NULL,
    [employment_status] nvarchar(50) NOT NULL DEFAULT N'Not Set',
    [education_level] nvarchar(100) NULL,
    [education_field] nvarchar(255) NULL,
    [resume_path] nvarchar(500) NULL,
    [resume_uploaded_at] datetime2 NULL,
    [latitude] float NULL,
    [longitude] float NULL,
    [salary_min] decimal(12,2) NULL,
    [created_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    [updated_at] datetime2 NULL,
    CONSTRAINT [PK__UserProf__AEBB701FDB4B6A55] PRIMARY KEY ([profile_id]),
    CONSTRAINT [FK__UserProfi__user___44FF419A] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [UserRoles] (
    [user_id] int NOT NULL,
    [role_id] int NOT NULL,
    [assigned_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    [revoked_at] datetime2 NULL,
    CONSTRAINT [PK__UserRole__6EDEA153FA53D7E2] PRIMARY KEY ([user_id], [role_id]),
    CONSTRAINT [FK__UserRoles__role___72C60C4A] FOREIGN KEY ([role_id]) REFERENCES [Roles] ([role_id]),
    CONSTRAINT [FK__UserRoles__user___71D1E811] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [UsersAudit] (
    [audit_id] int NOT NULL IDENTITY,
    [user_id] int NULL,
    [action] nvarchar(255) NOT NULL,
    [ip_address] nvarchar(50) NULL,
    [session_id] nvarchar(100) NULL,
    [occurred_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    CONSTRAINT [PK__UsersAud__5AF33E337E8CA838] PRIMARY KEY ([audit_id]),
    CONSTRAINT [FK__UsersAudi__user___0C85DE4D] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id])
);
GO


CREATE TABLE [UserSkills] (
    [user_id] int NOT NULL,
    [skill_id] int NOT NULL,
    [proficiency] int NOT NULL,
    [years_experience] int NOT NULL,
    CONSTRAINT [PK__UserSkil__36059F38C3490022] PRIMARY KEY ([user_id], [skill_id]),
    CONSTRAINT [FK__UserSkill__skill__7B5B524B] FOREIGN KEY ([skill_id]) REFERENCES [Skills] ([skill_id]),
    CONSTRAINT [FK__UserSkill__user___7A672E12] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [JobJobCategories] (
    [job_id] int NOT NULL,
    [category_id] int NOT NULL,
    CONSTRAINT [PK__JobJobCa__3366583E4ECFF396] PRIMARY KEY ([job_id], [category_id]),
    CONSTRAINT [FK__JobJobCat__categ__68487DD7] FOREIGN KEY ([category_id]) REFERENCES [JobCategories] ([category_id]) ON DELETE CASCADE,
    CONSTRAINT [FK__JobJobCat__job_i__6754599E] FOREIGN KEY ([job_id]) REFERENCES [Jobs] ([job_id]) ON DELETE CASCADE
);
GO


CREATE TABLE [JobSkills] (
    [job_id] int NOT NULL,
    [skill_id] int NOT NULL,
    [required_proficiency] int NOT NULL,
    [is_mandatory] bit NOT NULL,
    CONSTRAINT [PK__JobSkill__E1891E9273656A57] PRIMARY KEY ([job_id], [skill_id]),
    CONSTRAINT [FK__JobSkills__job_i__00200768] FOREIGN KEY ([job_id]) REFERENCES [Jobs] ([job_id]) ON DELETE CASCADE,
    CONSTRAINT [FK__JobSkills__skill__01142BA1] FOREIGN KEY ([skill_id]) REFERENCES [Skills] ([skill_id])
);
GO


CREATE TABLE [Orders] (
    [order_id] int NOT NULL IDENTITY,
    [job_id] int NOT NULL,
    [user_id] int NOT NULL,
    [resume_path] nvarchar(500) NULL,
    [submitted_at] datetime2 NOT NULL DEFAULT ((sysutcdatetime())),
    [order_status] nvarchar(50) NOT NULL,
    CONSTRAINT [PK__Orders__4659622998E48694] PRIMARY KEY ([order_id]),
    CONSTRAINT [FK__Orders__job_id__6D0D32F4] FOREIGN KEY ([job_id]) REFERENCES [Jobs] ([job_id]) ON DELETE CASCADE,
    CONSTRAINT [FK__Orders__user_id__6E01572D] FOREIGN KEY ([user_id]) REFERENCES [Users] ([user_id]) ON DELETE CASCADE
);
GO


CREATE UNIQUE INDEX [UQ__Companie__6D1B87CB6C19B83F] ON [Companies] ([company_name]);
GO


CREATE INDEX [IX_CompanyReviews_company_id] ON [CompanyReviews] ([company_id]);
GO


CREATE INDEX [IX_CompanyReviews_user_id] ON [CompanyReviews] ([user_id]);
GO


CREATE INDEX [IX_CompanyUsers_company_id] ON [CompanyUsers] ([company_id]);
GO


CREATE INDEX [IX_CompanyUsers_role_id] ON [CompanyUsers] ([role_id]);
GO


CREATE INDEX [IX_CompanyUsers_user_id] ON [CompanyUsers] ([user_id]);
GO


CREATE UNIQUE INDEX [UQ__JobCateg__5189E255EC404D0B] ON [JobCategories] ([category_name]);
GO


CREATE INDEX [IX_JobJobCategories_category_id] ON [JobJobCategories] ([category_id]);
GO


CREATE INDEX [IX_Jobs_company_id] ON [Jobs] ([company_id]);
GO


CREATE INDEX [IX_JobSkills_skill_id] ON [JobSkills] ([skill_id]);
GO


CREATE INDEX [IX_Notifications_user_id] ON [Notifications] ([user_id]);
GO


CREATE INDEX [IX_Orders_job_id] ON [Orders] ([job_id]);
GO


CREATE INDEX [IX_Orders_user_id] ON [Orders] ([user_id]);
GO


CREATE UNIQUE INDEX [UQ__Roles__783254B1FE68CB11] ON [Roles] ([role_name]);
GO


CREATE UNIQUE INDEX [UQ__Skills__73C038ADFB09AE79] ON [Skills] ([skill_name]);
GO


CREATE UNIQUE INDEX [UQ__UserProf__B9BE370EE5E6F1B9] ON [UserProfiles] ([user_id]);
GO


CREATE INDEX [IX_UserRoles_role_id] ON [UserRoles] ([role_id]);
GO


CREATE UNIQUE INDEX [UQ__Users__4449273AE9CFE598] ON [Users] ([national_number]);
GO


CREATE UNIQUE INDEX [UQ__Users__AB6E61645DBEE2AF] ON [Users] ([email]);
GO


CREATE INDEX [IX_UsersAudit_user_id] ON [UsersAudit] ([user_id]);
GO


CREATE INDEX [IX_UserSkills_skill_id] ON [UserSkills] ([skill_id]);
GO


