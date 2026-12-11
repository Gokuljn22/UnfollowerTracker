/*
  02-post-migration-grants.sql - run by an administrator AFTER migrations that create/alter protected tables. Idempotent.
  sqlcmd variable: $(DbName)
  Protects the audit trail from the API login. NOTE: this is access control, not absolute immutability -
  anyone with administrative rights on the server/database (sysadmin, db_owner) can still alter these rows,
  which is why audit access, retention and integrity are documented in Docs/security/audit-trail.md.
*/
:setvar DbName UnfollowersDev
SET NOCOUNT ON;
USE [$(DbName)];
GO
IF OBJECT_ID(N'[identity].[AuditEntry]', N'U') IS NOT NULL
BEGIN
    -- app may append and read, never change or remove
    DENY UPDATE, DELETE ON OBJECT::[identity].[AuditEntry] TO [unfollowers_app];
    GRANT SELECT, INSERT ON OBJECT::[identity].[AuditEntry] TO [unfollowers_app];
    PRINT N'AuditEntry: app login restricted to SELECT/INSERT.';
END
ELSE PRINT N'AuditEntry does not exist yet (migration A4 not applied) - nothing to protect.';
GO
-- future protected objects (deletion ledger is append/complete only; Session/RefreshToken need normal DML) are added here per migration
IF OBJECT_ID(N'[identity].[DeletionRequest]', N'U') IS NOT NULL
BEGIN
    DENY DELETE ON OBJECT::[identity].[DeletionRequest] TO [unfollowers_app];   -- the ledger must survive; rows may be inserted and completed (UPDATE) but not removed
    PRINT N'DeletionRequest: app login cannot DELETE.';
END
GO
