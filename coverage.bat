@echo off

setlocal

call "%~dp0..\..\Certification\set_tokens.bat"

set PROJECTNAME=CawdInterface
set TOKEN=%CSHARPV_CAWDINTERFACE_CODECOV_TOKEN%
set TESTPROJECTNAME=%PROJECTNAME%.Test
set PLATFORM=x64
set CONFIGURATION=Debug
set FRAMEWORK=net10.0
set RESULTFILENAME=Coverage-%PROJECTNAME%.xml
set RESULTFILEPATH="%~dp0Test\%TESTPROJECTNAME%\bin\%PLATFORM%\%CONFIGURATION%\%FRAMEWORK%\%RESULTFILENAME%"

set REPORTGENERATOR_VERSION=5.4.1
set REPORTGENERATOR=ReportGenerator.%REPORTGENERATOR_VERSION%
set REPORTGENERATOR_EXE=".\packages\%REPORTGENERATOR%\tools\net8.0\ReportGenerator.exe"

nuget install ReportGenerator -Version %REPORTGENERATOR_VERSION% -OutputDirectory packages
dotnet tool install -g dotnet-stryker --version 4.16.0

if '%TOKEN%' == '' goto error_token_not_set
if not exist %REPORTGENERATOR_EXE% goto error_package_not_found

if exist ".\Test\%TESTPROJECTNAME%\publish" rd /S /Q ".\Test\%TESTPROJECTNAME%\publish"

dotnet build ./Test/%TESTPROJECTNAME% /p:Platform=%PLATFORM% -c %CONFIGURATION% -f %FRAMEWORK%

if exist .\Test\%TESTPROJECTNAME%\*.log del .\Test\%TESTPROJECTNAME%\*.log
if exist %RESULTFILEPATH% del %RESULTFILEPATH%

dotnet test --output Detailed --coverage --coverage-output-format cobertura --coverage-output %RESULTFILEPATH%
if errorlevel 1 goto error_tests_failed

%REPORTGENERATOR_EXE% -reports:%RESULTFILEPATH% -targetdir:.\CoverageReports -reporttypes:Html;TextSummary "-assemblyfilters:+CSharpV.%PROJECTNAME%;+%TESTPROJECTNAME%" "-filefilters:-*.g.cs;-*\CompilerLifeCycle.Platform.cs;-*C-Sharp-V.StrykerTools*"
if exist .\CoverageReports\Summary.txt findstr /C:"coverage: " .\CoverageReports\Summary.txt

dotnet stryker --test-project ".\Test\%TESTPROJECTNAME%\%TESTPROJECTNAME%.csproj" --config-file ".\Test\%TESTPROJECTNAME%\stryker-config.json" --configuration:%CONFIGURATION% --output ".\Test\%TESTPROJECTNAME%"
if exist .\Test\%TESTPROJECTNAME%\.gitignore del .\Test\%TESTPROJECTNAME%\.gitignore

goto end

:error_token_not_set
echo ERROR: CodeCov token not set.
goto end

:error_package_not_found
echo ERROR: ReportGenerator not found.
goto end

:error_tests_failed
echo ERROR: Tests failed.
goto end

:end
if exist *.log del *.log
if exist *Result*.xml del *Result*.xml
