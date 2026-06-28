@echo off
echo ============================================
echo  Golden Lockpick - WITH Device Spoof
echo ============================================
echo.
echo  Make sure proxy_start.bat is running first!
echo.
REM Route all HTTPS through the proxy
set HTTPS_PROXY=http://127.0.0.1:8080
set HTTP_PROXY=http://127.0.0.1:8080
REM Trust mitmproxy's CA certificate
set REQUESTS_CA_BUNDLE=%USERPROFILE%\.mitmproxy\mitmproxy-ca-cert.pem

echo  Starting Golden Lockpick...
"C:\Users\himbe\Downloads\Golden Lockpick.exe"
pause
