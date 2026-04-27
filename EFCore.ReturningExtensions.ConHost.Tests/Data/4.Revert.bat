@echo off
setlocal

echo %~nx0

SET migration_name=%1
IF "%migration_name%" NEQ "" GOTO COMMAND

:PROMPT
SET /P migration_name=Migration Name: 

if '%migration_name%' equ '' (
	echo 'Missing required migrations name'
	GOTO END
)
 
:COMMAND
dotnet ef database update %migration_name% -c QueueTasksDbContext -p ../EFCore.ReturningExtensions.ConHost.Tests.csproj -s ../EFCore.ReturningExtensions.ConHost.Tests.csproj --no-build

pause

:END
endlocal
echo on