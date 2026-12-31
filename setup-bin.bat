@echo off
rem Run once after cloning, AFTER "Restore NuGet Packages" in Visual Studio.
rem Git ignores Bin, so this rebuilds it from the packages folder.
rem If you update a NuGet package, update its version in the list below.
setlocal
cd /d "%~dp0"
set "FAILED="
if not exist "Bin" mkdir "Bin"

for %%F in (
  "Microsoft.CodeDom.Providers.DotNetCompilerPlatform.4.1.0\lib\net472\Microsoft.CodeDom.Providers.DotNetCompilerPlatform.dll"
  "Microsoft.AspNet.FriendlyUrls.Core.1.0.2\lib\net45\Microsoft.AspNet.FriendlyUrls.dll"
  "AjaxControlToolkit.20.1.0\lib\net40\AjaxControlToolkit.dll"
  "BouncyCastle.Cryptography.2.6.2\lib\net461\BouncyCastle.Cryptography.dll"
  "iTextSharp.5.5.13.5\lib\net461\itextsharp.dll"
  "Newtonsoft.Json.13.0.4\lib\net45\Newtonsoft.Json.dll"
  "Select.HtmlToPdf.26.3.0\lib\net40\Select.HtmlToPdf.dll"
  "Select.HtmlToPdf.26.3.0\lib\net40\Select.Html.dep"
  "ZXing.Net.0.16.11\lib\net48\zxing.dll"
  "ZXing.Net.0.16.11\lib\net48\zxing.presentation.dll"
  "ClosedXML_Excel.1.0.0\lib\Spire.Common.dll"
  "ClosedXML_Excel.1.0.0\lib\Spire.License.dll"
  "ClosedXML_Excel.1.0.0\lib\Spire.Pdf.dll"
  "ClosedXML_Excel.1.0.0\lib\Spire.XLS.dll"
) do (
  copy /Y "packages\%%~F" "Bin\" >nul
  if errorlevel 1 (
    echo FAILED: packages\%%~F
    set "FAILED=1"
  )
)

xcopy "packages\Microsoft.CodeDom.Providers.DotNetCompilerPlatform.4.1.0\tools\Roslyn-4.1.0" "Bin\roslyn" /E /I /Y /Q >nul
if errorlevel 1 (
  echo FAILED: Roslyn compiler folder
  set "FAILED=1"
)

if not exist "secret.config" echo WARNING: secret.config is missing. Copy it from your old project folder.
if not exist "machineKey.config" echo WARNING: machineKey.config is missing. Copy it from your old project folder.

echo.
if defined FAILED (
  echo NOT FINISHED. Stop the site, restore NuGet packages, then run this again.
) else (
  echo DONE. Bin is ready. Open KSVJ.slnx, rebuild and run.
)
pause
