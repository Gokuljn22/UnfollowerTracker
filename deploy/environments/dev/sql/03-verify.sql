/* 03-verify.sql - read-only. Every line must print OK. sqlcmd variable: $(DbName) */
:setvar DbName UnfollowersDev
SET NOCOUNT ON;
USE [$(DbName)];
GO
DECLARE @fail int = 0;
-- no sysadmin / powerful roles
IF IS_SRVROLEMEMBER(N'sysadmin', N'unfollowers_app') = 1 BEGIN PRINT N'FAIL app login is sysadmin'; SET @fail += 1; END ELSE PRINT N'OK   app login is not sysadmin';
IF IS_SRVROLEMEMBER(N'sysadmin', N'unfollowers_migrator') = 1 BEGIN PRINT N'FAIL migrator login is sysadmin'; SET @fail += 1; END ELSE PRINT N'OK   migrator login is not sysadmin';
IF IS_ROLEMEMBER(N'db_owner', N'unfollowers_app') = 1 OR IS_ROLEMEMBER(N'db_ddladmin', N'unfollowers_app') = 1 BEGIN PRINT N'FAIL app user has db_owner/db_ddladmin'; SET @fail += 1; END ELSE PRINT N'OK   app user has no db_owner/db_ddladmin';
IF IS_ROLEMEMBER(N'db_owner', N'unfollowers_migrator') = 1 BEGIN PRINT N'FAIL migrator is db_owner'; SET @fail += 1; END ELSE PRINT N'OK   migrator is not db_owner';
-- effective permissions (impersonation, restored afterwards)
EXECUTE AS USER = N'unfollowers_app';
IF HAS_PERMS_BY_NAME(N'identity', N'SCHEMA', N'ALTER') = 1 BEGIN PRINT N'FAIL app can ALTER schema identity'; SET @fail += 1; END ELSE PRINT N'OK   app cannot ALTER schema identity';
IF HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CREATE TABLE') = 1 BEGIN PRINT N'FAIL app can CREATE TABLE'; SET @fail += 1; END ELSE PRINT N'OK   app cannot CREATE TABLE';
IF EXISTS (SELECT 1 FROM sys.fn_my_permissions(N'identity', N'SCHEMA') WHERE permission_name = N'INSERT') PRINT N'OK   app can INSERT in schema identity' ELSE BEGIN PRINT N'FAIL app cannot INSERT in schema identity'; SET @fail += 1; END;
IF OBJECT_ID(N'[identity].[AuditEntry]', N'U') IS NOT NULL
BEGIN
    IF HAS_PERMS_BY_NAME(N'identity.AuditEntry', N'OBJECT', N'UPDATE') = 1 OR HAS_PERMS_BY_NAME(N'identity.AuditEntry', N'OBJECT', N'DELETE') = 1 BEGIN PRINT N'FAIL app can UPDATE/DELETE audit entries'; SET @fail += 1; END ELSE PRINT N'OK   app cannot UPDATE/DELETE audit entries';
    IF HAS_PERMS_BY_NAME(N'identity.AuditEntry', N'OBJECT', N'INSERT') = 1 PRINT N'OK   app can INSERT audit entries' ELSE BEGIN PRINT N'FAIL app cannot INSERT audit entries'; SET @fail += 1; END;
END ELSE PRINT N'SKIP audit checks: AuditEntry not created yet';
REVERT;
EXECUTE AS USER = N'unfollowers_migrator';
IF HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CREATE TABLE') = 1 PRINT N'OK   migrator can CREATE TABLE' ELSE BEGIN PRINT N'FAIL migrator cannot CREATE TABLE'; SET @fail += 1; END;
IF HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'ALTER ANY USER') = 1 BEGIN PRINT N'FAIL migrator can manage users'; SET @fail += 1; END ELSE PRINT N'OK   migrator cannot manage users';
REVERT;
-- other databases are not reachable through these users (mapped users exist only here)
SELECT N'databases where app login has a user mapped' AS info, COUNT(*) AS n
FROM sys.databases d WHERE d.database_id > 4 AND HAS_DBACCESS(d.name) IS NOT NULL;   -- informational (run as admin)
IF @fail = 0 PRINT N'ALL CHECKS PASSED'; ELSE PRINT CONCAT(N'CHECKS FAILED: ', @fail);
GO

