@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /optimize /out:Conectar-IA.exe /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ConectarIA.cs
powershell -NoProfile -Command "$f='Conectar-IA.exe'; $v=(Get-Item $f).VersionInfo.FileVersion; $h=(Get-FileHash $f -Algorithm SHA256).Hash; [IO.File]::WriteAllText(\"$PWD\versao.json\", (@{versao=$v;sha256=$h} | ConvertTo-Json -Compress))"
