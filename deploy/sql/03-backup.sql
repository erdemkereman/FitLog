-- DBA: choose an existing secure directory writable by the SQL Server service.
-- SQL Server paths are on the DATABASE server, not the API VPS.
-- Unique timestamp makes the script safe to rerun without overwriting a backup.
USE [master];
GO
DECLARE @Directory nvarchar(260) = N'REPLACE_BACKUP_DIRECTORY';
IF @Directory LIKE N'REPLACE[_]%'
    THROW 51003, 'Set the SQL Server backup directory first.', 1;
DECLARE @BackupFile nvarchar(4000) = @Directory + N'/FitLogDb_'
    + CONVERT(nvarchar(8), GETUTCDATE(), 112) + N'_'
    + REPLACE(CONVERT(nvarchar(12), GETUTCDATE(), 114), N':', N'')
    + N'_' + CONVERT(nvarchar(36), NEWID()) + N'.bak';
BACKUP DATABASE [FitLogDb] TO DISK = @BackupFile WITH COPY_ONLY, CHECKSUM, STATS = 10;
RESTORE VERIFYONLY FROM DISK = @BackupFile WITH CHECKSUM;
SELECT @BackupFile AS BackupFile;
GO
