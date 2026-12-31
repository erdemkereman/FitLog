-- Run as an authorized DBA in SSMS on the existing licensed SQL Server.
-- Edit a PRIVATE copy: use two unique, strong passwords from a password manager.
-- Never commit that copy. Escape any single quote in a SQL string by doubling it.
USE [master];
GO
DECLARE @AppPassword nvarchar(128) = N'REPLACE_WITH_APP_PASSWORD';
DECLARE @MigrationPassword nvarchar(128) = N'REPLACE_WITH_MIGRATION_PASSWORD';

IF @AppPassword LIKE N'REPLACE[_]%' OR @MigrationPassword LIKE N'REPLACE[_]%'
   OR @AppPassword = @MigrationPassword
   OR LEN(@AppPassword) < 24 OR LEN(@MigrationPassword) < 24
    THROW 51000, 'Provide two different strong passwords in a private copy.', 1;

IF DB_ID(N'FitLogDb') IS NULL
    EXEC(N'CREATE DATABASE [FitLogDb]');

DECLARE @sql nvarchar(max);
IF SUSER_ID(N'fitlog_app') IS NULL
BEGIN
    SET @sql = N'CREATE LOGIN [fitlog_app] WITH PASSWORD = '
        + QUOTENAME(@AppPassword, '''')
        + N', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [FitLogDb]';
    EXEC sys.sp_executesql @sql;
END;
IF SUSER_ID(N'fitlog_migrator') IS NULL
BEGIN
    SET @sql = N'CREATE LOGIN [fitlog_migrator] WITH PASSWORD = '
        + QUOTENAME(@MigrationPassword, '''')
        + N', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [FitLogDb]';
    EXEC sys.sp_executesql @sql;
END;
GO
USE [FitLogDb];
GO
IF DATABASE_PRINCIPAL_ID(N'fitlog_app') IS NULL
    CREATE USER [fitlog_app] FOR LOGIN [fitlog_app];
IF DATABASE_PRINCIPAL_ID(N'fitlog_migrator') IS NULL
    CREATE USER [fitlog_migrator] FOR LOGIN [fitlog_migrator];

IF SUSER_SID(N'fitlog_app') <> (SELECT sid FROM sys.database_principals WHERE name = N'fitlog_app')
   OR SUSER_SID(N'fitlog_migrator') <> (SELECT sid FROM sys.database_principals WHERE name = N'fitlog_migrator')
    THROW 51001, 'Existing database users have unexpected login mapping.', 1;

IF DATABASE_PRINCIPAL_ID(N'fitlog_runtime') IS NULL
    CREATE ROLE [fitlog_runtime];

IF IS_ROLEMEMBER(N'fitlog_runtime', N'fitlog_app') = 0
    ALTER ROLE [fitlog_runtime] ADD MEMBER [fitlog_app];
-- EF migrations can create/alter objects and migrate data inside FitLogDb only.
IF IS_ROLEMEMBER(N'db_ddladmin', N'fitlog_migrator') = 0
    ALTER ROLE [db_ddladmin] ADD MEMBER [fitlog_migrator];
IF IS_ROLEMEMBER(N'db_datareader', N'fitlog_migrator') = 0
    ALTER ROLE [db_datareader] ADD MEMBER [fitlog_migrator];
IF IS_ROLEMEMBER(N'db_datawriter', N'fitlog_migrator') = 0
    ALTER ROLE [db_datawriter] ADD MEMBER [fitlog_migrator];

-- Existing identities must not have broader grants or membership (audit separately).
-- Before first API deployment: apply migration bundle, then run 02-runtime-grants.sql.
GO
