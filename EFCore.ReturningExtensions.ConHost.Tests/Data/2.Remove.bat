@echo off
setlocal

echo %~nx0

dotnet ef migrations remove -c QueueTasksDbContext -p ../EFCore.ReturningExtensions.ConHost.Tests.csproj -s ../EFCore.ReturningExtensions.ConHost.Tests.csproj

pause

    endlocal
echo on