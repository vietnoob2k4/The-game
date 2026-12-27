@echo off
title Chuyen toan bo Unity & Setting sang o D:
echo Dang yeu cau quyen Administrator de chay move_unity_to_d.ps1 ...
powershell -NoProfile -Command "$f = '%~dp0move_unity_to_d.ps1'; $q = [char]34; Start-Process powershell.exe -Verb RunAs -ArgumentList ('-NoProfile -ExecutionPolicy Bypass -File ' + $q + $f + $q)"
