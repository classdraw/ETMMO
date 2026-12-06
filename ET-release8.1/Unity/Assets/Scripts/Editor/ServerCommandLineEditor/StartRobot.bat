@echo off
chcp 936 >nul
cd /d "%~dp0"
title ET Robot Process=2
echo.
echo [1] 先启动 Unity ServerTools 游戏服
echo [2] 参数已写入 RobotRun.args，本进程自动刷机器人
echo.
App.exe --Process=2 --Console=1 --Develop=__DEVELOP__ --LogLevel=1 --StartConfig=__STARTCONFIG__
echo.
echo 执行完毕，可关闭本窗口。
pause >nul