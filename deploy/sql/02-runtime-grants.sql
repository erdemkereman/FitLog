-- Run by DBA after the initial migration bundle, before starting the API.
-- Future migrations that add tables must be accompanied by an explicit grant review.
USE [FitLogDb];
GO
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR
   OBJECT_ID(N'dbo.Exercises', N'U') IS NULL OR
   OBJECT_ID(N'dbo.Workouts', N'U') IS NULL OR
   OBJECT_ID(N'dbo.WorkoutExercises', N'U') IS NULL OR
   OBJECT_ID(N'dbo.WorkoutSets', N'U') IS NULL OR
   OBJECT_ID(N'dbo.WorkoutSessions', N'U') IS NULL OR
   OBJECT_ID(N'dbo.SessionExercises', N'U') IS NULL OR
   OBJECT_ID(N'dbo.SessionSets', N'U') IS NULL
    THROW 51002, 'Application schema is incomplete. Apply the migration bundle first.', 1;

GRANT SELECT, INSERT ON OBJECT::dbo.Users TO [fitlog_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Exercises TO [fitlog_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.Workouts TO [fitlog_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.WorkoutExercises TO [fitlog_runtime];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::dbo.WorkoutSets TO [fitlog_runtime];
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.WorkoutSessions TO [fitlog_runtime];
GRANT SELECT, INSERT ON OBJECT::dbo.SessionExercises TO [fitlog_runtime];
GRANT SELECT, INSERT ON OBJECT::dbo.SessionSets TO [fitlog_runtime];
GO
-- Verify the app identity's effective permissions; DBA reviews existing grants/roles.
EXECUTE AS USER = N'fitlog_app';
SELECT HAS_PERMS_BY_NAME(N'dbo.Users', N'OBJECT', N'SELECT') AS CanReadUsers,
       HAS_PERMS_BY_NAME(N'dbo.Users', N'OBJECT', N'INSERT') AS CanRegister,
       HAS_PERMS_BY_NAME(N'dbo.__EFMigrationsHistory', N'OBJECT', N'INSERT') AS CanWriteMigrationHistory,
       HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CREATE TABLE') AS CanCreateTable;
REVERT;
GO
