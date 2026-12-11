/* 99-rollback-drop-logins.sql - removes the two dev principals. Database objects and data are NOT touched. sqlcmd variable: $(DbName) */
:setvar DbName UnfollowersDev
USE [$(DbName)];
GO
IF USER_ID(N'unfollowers_app') IS NOT NULL DROP USER [unfollowers_app];
IF USER_ID(N'unfollowers_migrator') IS NOT NULL DROP USER [unfollowers_migrator];
GO
USE [master];
IF SUSER_ID(N'unfollowers_app') IS NOT NULL DROP LOGIN [unfollowers_app];
IF SUSER_ID(N'unfollowers_migrator') IS NOT NULL DROP LOGIN [unfollowers_migrator];
GO
PRINT N'Rolled back. Restore the previous connection string in user-secrets if you need the old setup.';
