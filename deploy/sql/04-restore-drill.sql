-- DBA: run on an isolated SQL Server or isolated non-production restore area.
-- This NEVER restores over FitLogDb or requests WITH REPLACE.
USE [master];
GO
DECLARE @BackupFile nvarchar(4000) = N'REPLACE_BACKUP_FILE';
IF @BackupFile LIKE N'REPLACE[_]%'
    THROW 51004, 'Set the verified backup file first.', 1;
RESTORE FILELISTONLY FROM DISK = @BackupFile;
GO
-- Use the logical names returned above. Adjust the number of MOVE entries if
-- the source has additional files. Choose NEW paths for the restore drill.
DECLARE @BackupFile nvarchar(4000) = N'REPLACE_BACKUP_FILE';
DECLARE @DataLogical sysname = N'REPLACE_DATA_LOGICAL_NAME';
DECLARE @LogLogical sysname = N'REPLACE_LOG_LOGICAL_NAME';
DECLARE @DataFile nvarchar(4000) = N'REPLACE_TEST_MDF_PATH';
DECLARE @LogFile nvarchar(4000) = N'REPLACE_TEST_LDF_PATH';
IF @BackupFile LIKE N'REPLACE[_]%' OR @DataLogical LIKE N'REPLACE[_]%'
   OR @LogLogical LIKE N'REPLACE[_]%' OR @DataFile LIKE N'REPLACE[_]%'
   OR @LogFile LIKE N'REPLACE[_]%'
    THROW 51005, 'Set backup path, logical names and isolated data/log paths.', 1;
IF DB_ID(N'FitLogRestoreDrill') IS NOT NULL
    THROW 51006, 'Restore drill database already exists. Choose a new isolated drill.', 1;
RESTORE DATABASE [FitLogRestoreDrill] FROM DISK = @BackupFile
    WITH MOVE @DataLogical TO @DataFile, MOVE @LogLogical TO @LogFile,
    CHECKSUM, RECOVERY, STATS = 10;
DBCC CHECKDB(N'FitLogRestoreDrill') WITH NO_INFOMSGS;
SELECT COUNT_BIG(*) AS UserCount FROM [FitLogRestoreDrill].dbo.Users;
SELECT COUNT_BIG(*) AS WorkoutCount FROM [FitLogRestoreDrill].dbo.Workouts;
GO
