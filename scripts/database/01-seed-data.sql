-- Dawwir Platform | DW-2 | Reference data
-- Select the intended database before execution. No database is created or deleted.
-- Run after InitialCreate. Existing records are preserved.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF EXISTS (
        SELECT 1 FROM dbo.Roles r
        JOIN (VALUES (N'User', N'System'), (N'Admin', N'System'),
                     (N'Owner', N'Company'), (N'HR', N'Company'),
                     (N'Recruiter', N'Company')) v(role_name, role_scope)
          ON r.role_name = v.role_name
        WHERE r.role_scope <> v.role_scope
    )
        THROW 50001, 'Existing role has an unexpected scope.', 1;

    INSERT INTO dbo.Roles (role_name, role_scope)
    SELECT v.role_name, v.role_scope
    FROM (VALUES
        (N'User', N'System'),
        (N'Admin', N'System'),
        (N'Owner', N'Company'),
        (N'HR', N'Company'),
        (N'Recruiter', N'Company')
    ) AS v(role_name, role_scope)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Roles AS t WITH (UPDLOCK, HOLDLOCK)
        WHERE t.role_name = v.role_name
    );
    PRINT CONCAT('Roles inserted: ', @@ROWCOUNT);

    INSERT INTO dbo.JobCategories (category_name)
    SELECT v.category_name
    FROM (VALUES
        (N'Information Technology'),
        (N'Software Development'),
        (N'Engineering'),
        (N'Marketing'),
        (N'Sales'),
        (N'Human Resources'),
        (N'Finance'),
        (N'Accounting'),
        (N'Education'),
        (N'Healthcare'),
        (N'Graphic Design'),
        (N'Customer Service'),
        (N'Administration'),
        (N'Operations'),
        (N'Project Management'),
        (N'Business Development'),
        (N'Data Analysis'),
        (N'Cyber Security'),
        (N'Logistics'),
        (N'Architecture'),
        (N'Media'),
        (N'Translation'),
        (N'Other')
    ) AS v(category_name)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.JobCategories AS t WITH (UPDLOCK, HOLDLOCK)
        WHERE t.category_name = v.category_name
    );
    PRINT CONCAT('JobCategories inserted: ', @@ROWCOUNT);

    INSERT INTO dbo.Skills (skill_name)
    SELECT v.skill_name
    FROM (VALUES
        (N'Angular'),
        (N'React'),
        (N'Vue.js'),
        (N'TypeScript'),
        (N'JavaScript'),
        (N'HTML'),
        (N'CSS'),
        (N'SCSS'),
        (N'Bootstrap'),
        (N'Tailwind CSS'),
        (N'C#'),
        (N'ASP.NET Core'),
        (N'Entity Framework Core'),
        (N'Java'),
        (N'Spring Boot'),
        (N'Python'),
        (N'Django'),
        (N'FastAPI'),
        (N'PHP'),
        (N'Laravel'),
        (N'Node.js'),
        (N'NestJS'),
        (N'SQL'),
        (N'SQL Server'),
        (N'PostgreSQL'),
        (N'MySQL'),
        (N'MongoDB'),
        (N'Redis'),
        (N'Git'),
        (N'GitHub'),
        (N'Docker'),
        (N'Kubernetes'),
        (N'REST API'),
        (N'GraphQL'),
        (N'SignalR'),
        (N'Linux'),
        (N'AWS'),
        (N'Microsoft Azure'),
        (N'CI/CD'),
        (N'Software Testing'),
        (N'Unit Testing'),
        (N'Cyber Security'),
        (N'Networking'),
        (N'Data Analysis'),
        (N'Machine Learning'),
        (N'Artificial Intelligence'),
        (N'Power BI'),
        (N'Microsoft Excel'),
        (N'Microsoft Word'),
        (N'Microsoft PowerPoint'),
        (N'UI/UX Design'),
        (N'Figma'),
        (N'Adobe Photoshop'),
        (N'Adobe Illustrator'),
        (N'Graphic Design'),
        (N'AutoCAD'),
        (N'Revit'),
        (N'SolidWorks'),
        (N'Project Management'),
        (N'Product Management'),
        (N'Business Analysis'),
        (N'Business Development'),
        (N'Digital Marketing'),
        (N'Social Media Management'),
        (N'SEO'),
        (N'Content Writing'),
        (N'Copywriting'),
        (N'Accounting'),
        (N'Financial Analysis'),
        (N'Budget Management'),
        (N'Sales'),
        (N'Negotiation'),
        (N'Customer Service'),
        (N'Human Resources'),
        (N'Recruitment'),
        (N'Training'),
        (N'Teaching'),
        (N'Data Entry'),
        (N'Office Administration'),
        (N'Supply Chain Management'),
        (N'Quality Assurance'),
        (N'Communication'),
        (N'Teamwork'),
        (N'Leadership'),
        (N'Problem Solving'),
        (N'Critical Thinking'),
        (N'Time Management'),
        (N'Adaptability'),
        (N'Creativity'),
        (N'Decision Making'),
        (N'Attention to Detail'),
        (N'Presentation Skills'),
        (N'Conflict Resolution'),
        (N'Organization'),
        (N'Analytical Thinking'),
        (N'Active Listening'),
        (N'Working Under Pressure'),
        (N'Arabic'),
        (N'English'),
        (N'French'),
        (N'German'),
        (N'Turkish'),
        (N'Spanish'),
        (N'Translation')
    ) AS v(skill_name)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Skills AS t WITH (UPDLOCK, HOLDLOCK)
        WHERE t.skill_name = v.skill_name
    );
    PRINT CONCAT('Skills inserted: ', @@ROWCOUNT);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT 'Roles' AS TableName, COUNT(*) AS Total FROM dbo.Roles
UNION ALL SELECT 'JobCategories', COUNT(*) FROM dbo.JobCategories
UNION ALL SELECT 'Skills', COUNT(*) FROM dbo.Skills;
