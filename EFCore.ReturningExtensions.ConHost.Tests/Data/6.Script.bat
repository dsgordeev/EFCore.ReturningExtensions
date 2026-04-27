@echo off
setlocal

echo %~nx0

del script.sql > nul 2>&1
dotnet ef migrations script 20261203092238_B 20261203090735_A -c QueueTasksDbContext -p ../EFCore.ReturningExtensions.ConHost.Tests.csproj -s ../EFCore.ReturningExtensions.ConHost.Tests.csproj --output script.sql

pause
endlocal
echo on
