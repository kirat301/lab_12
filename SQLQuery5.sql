USE ShopDB;
GO

INSERT INTO dbo.Users
    (Login, PasswordHash, Salt, Role, FullName, IsActive)
VALUES
    ('operator', '', '', 'Operator', N'Оператор', 1);
GO

SELECT Id, Login, FullName, Role, IsActive
FROM dbo.Users;