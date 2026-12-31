@echo off
setlocal
pushd "%~dp0"
call watch.cmd -Unlimited -Fresh -PolicyFolder results\split75 -BonusModel results\bonusSearch\bonus.csv %*
popd
