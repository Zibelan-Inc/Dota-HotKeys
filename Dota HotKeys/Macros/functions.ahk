#NoEnv
#Persistent
#SingleInstance, Force
SendMode, Input
SetWorkingDir, %A_ScriptDir%
SetTitleMatchMode, 2
SetTitleMatchMode, Fast

SendInput(hotkeys, hotkeys2){
	Send, {%hotkeys%}
	Sleep 500
    Send, {%hotkeys2%}
	return
}
