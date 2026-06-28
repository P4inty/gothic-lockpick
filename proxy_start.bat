@echo off
echo ============================================
echo  Golden Lockpick - Device Spoof Proxy
echo ============================================
echo.
echo  Starting proxy on port 8080...
echo  Keep this window open while using the tool.
echo  Press Ctrl+C to stop.
echo.
cd /d D:\dev\gothic-lockpick
mitmdump -s device_spoof.py --listen-port 8080 --set block_global=false
pause
