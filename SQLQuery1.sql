CREATE TABLE Users
(
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Login NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(64) NOT NULL,
    Salt NVARCHAR(32) NOT NULL,
    Role NVARCHAR(20) NOT NULL
        CHECK (Role IN ('Admin', 'Manager', 'Operator')),
    FullName NVARCHAR(100) NULL,
    IsActive BIT NOT NULL DEFAULT 1
);