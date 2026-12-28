@echo off
rem Gera o EXE portatil em .\pronto. Precisa do SDK do .NET 10: https://dotnet.microsoft.com/download
dotnet test testes || exit /b 1
dotnet publish src\App -c Release -p:Portatil=true -p:DebugType=none -o pronto || exit /b 1
echo Pronto: %~dp0pronto\CodigosNaTela.exe
