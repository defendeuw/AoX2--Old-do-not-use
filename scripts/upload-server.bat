@echo off
REM Upload AoX server files to VPS using pscp (PuTTY)

echo Uploading server files to VPS...
echo.

REM Upload package.json
echo [1/4] Uploading package.json...
echo Snowman| pscp -pw Snowman d:\AoX\AoX2\server\package.json root@217.154.63.61:/opt/aox-relay/

REM Upload server.js
echo [2/4] Uploading server.js...
echo Snowman| pscp -pw Snowman d:\AoX\AoX2\server\server.js root@217.154.63.61:/opt/aox-relay/

REM Upload README
echo [3/4] Uploading README.md...
echo Snowman| pscp -pw Snowman d:\AoX\AoX2\server\README.md root@217.154.63.61:/opt/aox-relay/

REM Upload public directory
echo [4/4] Uploading public directory...
echo Snowman| pscp -r -pw Snowman d:\AoX\AoX2\server\public root@217.154.63.61:/opt/aox-relay/

echo.
echo Upload complete!
echo.
pause
