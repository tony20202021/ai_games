@echo off
setlocal
call "%~dp0watch.cmd" -ShelfRoutes "%~dp0results\routes\routes.csv" %*
