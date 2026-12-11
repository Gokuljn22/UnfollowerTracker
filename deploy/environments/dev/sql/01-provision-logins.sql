/*
  01-provision-logins.sql  - DEV ONLY, idempotent, run by a SQL Server administrator.
  sqlcmd variables (supply at run time; never store in files):
    $(AppPassword)       password for login unfollowers_app
    $(MigratorPassword)  password for login unfollowers_migrator
    $(DbName)            target database (e.g. UnfollowersDev)
  Design (Phase A, A1):
    unfollowers_app      runtime login for the API: DML on schema [identity] only. No DDL, no roles, no server permissions.
    unfollowers_migrator schema-changing login used ONLY by the migration step. Not used by the running API.
  This script does NOT touch any other database and creates NO sysadmin or db_owner principals.
*/
:setvar DbName UnfollowersDev
SET NOCOUNT ON;
SET XACT_ABORT ON;

-- Guard: refuse to run against system or unexpected databases
IF DB_ID(N'$(DbName)') IS NULL BEGIN RAISERROR(N'Database $(DbName) does not exist. Create it first as an administrator (CREATE DATABASE) - the migration login deliberately cannot create databases.', 16, 1); RETURN; END
IF N'$(DbName)' IN (N'master', N'model', N'msdb', N'tempdb') BEGIN RAISERROR(N'Refusing to run against a system database.', 16, 1); RETURN; END
GO

-- 1. Server-level logins (SQL authentication, no expiry bypass, policy enforced)
IF SUSER_ID(N'unfollowers_app') IS NULL
    CREATE LOGIN [unfollowers_app] WITH PASSWORD = N'$(AppPassword)', DEFAULT_DATABASE = [$(DbName)], CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;
IF SUSER_ID(N'unfollowers_migrator') IS NULL
    CREATE LOGIN [unfollowers_migrator] WITH PASSWORD = N'$(MigratorPassword)', DEFAULT_DATABASE = [$(DbName)], CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;
GO

USE [$(DbName)];
GO

-- 2. Database users (no default schema that could surprise object resolution)
IF USER_ID(N'unfollowers_app') IS NULL CREATE USER [unfollowers_app] FOR LOGIN [unfollowers_app] WITH DEFAULT_SCHEMA = [identity];
IF USER_ID(N'unfollowers_migrator') IS NULL CREATE USER [unfollowers_migrator] FOR LOGIN [unfollowers_migrator] WITH DEFAULT_SCHEMA = [identity];
GO

-- 3. Schema [identity] must exist for schema-scoped grants (owned by dbo; migrations create the tables)
IF SCHEMA_ID(N'identity') IS NULL EXEC (N'CREATE SCHEMA [identity] AUTHORIZATION [dbo]');
GO

-- 4. Make sure neither principal holds any powerful role (idempotent clean-up)
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'ALTER ROLE ' + QUOTENAME(r.name) + N' DROP MEMBER ' + QUOTENAME(m.name) + N';'
FROM sys.database_role_members rm
JOIN sys.database_principals r ON r.principal_id = rm.role_principal_id
JOIN sys.database_principals m ON m.principal_id = rm.member_principal_id
WHERE m.name IN (N'unfollowers_app', N'unfollowers_migrator') AND r.name IN (N'db_owner', N'db_securityadmin', N'db_accessadmin', N'db_backupoperator');
EXEC (@sql);
GO

-- 5. APP login: data access to schema [identity] only
GRANT SELECT, INSERT, UPDATE, DELETE ON SCHEMA::[identity] TO [unfollowers_app];
-- explicit denials of schema-changing and security permissions
-- NOTE: do not DENY CONTROL here - it implies and therefore denies SELECT/INSERT/UPDATE/DELETE as well.
DENY ALTER, REFERENCES ON SCHEMA::[identity] TO [unfollowers_app];
DENY CREATE TABLE, CREATE VIEW, CREATE PROCEDURE, CREATE FUNCTION, CREATE SCHEMA, ALTER ANY SCHEMA, ALTER ANY USER, ALTER ANY ROLE TO [unfollowers_app];
-- audit-table protection is applied by 02-post-migration-grants.sql once the table exists
GO

-- 6. MIGRATOR login: may change the structure of schema [identity] and read/write data needed by data-fix migrations.
--    Not a member of db_owner; cannot manage principals or permissions.
IF IS_ROLEMEMBER(N'db_ddladmin', N'unfollowers_migrator') <> 1 ALTER ROLE [db_ddladmin] ADD MEMBER [unfollowers_migrator];
GRANT SELECT, INSERT, UPDATE, DELETE, ALTER, REFERENCES ON SCHEMA::[identity] TO [unfollowers_migrator];
GRANT CREATE TABLE TO [unfollowers_migrator];
GO

PRINT N'01-provision-logins: done. Next: store connection strings in user-secrets, run 03-verify.sql.';

