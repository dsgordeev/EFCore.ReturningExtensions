@echo off
setlocal

SET migration_name=%1
IF "%migration_name%" NEQ "" GOTO COMMAND

:PROMPT
SET /P migration_name=Migration Name: 
IF / I "%migration_name%" EQU "" GOTO END

:COMMAND
echo Run % ~nx0 with migration name [%migration_name%]
dotnet ef migrations add %migration_name% -c QueueTasksDbContext -p ../EFCore.ReturningExtensions.ConHost.Tests.csproj -s ../EFCore.ReturningExtensions.ConHost.Tests.csproj

pause

:END
endlocal
echo on