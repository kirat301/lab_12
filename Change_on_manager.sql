USE ShopDB;

UPDATE dbo.Users
SET Role = 'Manager'
WHERE Login = 'operator';

SELECT Login, FullName, Role
FROM dbo.Users;