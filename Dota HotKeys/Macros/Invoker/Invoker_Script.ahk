
; ____________________________ Invoker Script ____________________________
;
; 						 Zibelan Inc
; ________________________________________________________________________

#NoEnv
#Persistent
#SingleInstance, Force
SendMode, Input
SetWorkingDir, %A_ScriptDir%
SetTitleMatchMode, 2
SetTitleMatchMode, Fast

; ========================================================================

global states:= ["qqq","www","eee"]
global i
global Gui
global bol := false

; ========================================================================

IniRead, item1a, %A_ScriptDir%\Config.ini, Keys, item1, A_Space
IniRead, item2a, %A_ScriptDir%\Config.ini, Keys, item2, A_Space
IniRead, item3a, %A_ScriptDir%\Config.ini, Keys, item3, A_Space
IniRead, item4a, %A_ScriptDir%\Config.ini, Keys, item4, A_Space
IniRead, item5a, %A_ScriptDir%\Config.ini, Keys, item5, A_Space
IniRead, item6a, %A_ScriptDir%\Config.ini, Keys, item6, A_Space

IniRead, item1b, %A_ScriptDir%\Config.ini, Keys2, item1, A_Space
IniRead, item2b, %A_ScriptDir%\Config.ini, Keys2, item2, A_Space
IniRead, item3b, %A_ScriptDir%\Config.ini, Keys2, item3, A_Space
IniRead, item4b, %A_ScriptDir%\Config.ini, Keys2, item4, A_Space
IniRead, item5b, %A_ScriptDir%\Config.ini, Keys2, item5, A_Space
IniRead, item6b, %A_ScriptDir%\Config.ini, Keys2, item6, A_Space

global hotkeys1a = item1a
global hotkeys2a = item2a
global hotkeys3a = item3a
global hotkeys4a = item4a
global hotkeys5a = item5a
global hotkeys6a = item6a

global hotkeys1b = item1b
global hotkeys2b = item2b
global hotkeys3b = item3b
global hotkeys4b = item4b
global hotkeys5b = item5b
global hotkeys6b = item6b

; ========================================================================

Gui_Invoker()

; ========================================================================

CapsLock::Invoker_ChangeState()

LAlt & q::    
  Send, qqq
return

LAlt & w::  
  Send, www
return

LAlt & e::  
  Send, eee
return

LAlt & h::
  if (!bol)
  {
    Gui, Hide
	bol := true
  }
  else
  {
    Gui, Show
	bol := false
  }
return

^q::Invoker_Spell("Coldsnap")
^w::Invoker_Spell("GhostWalk")
^e::Invoker_Spell("IceWall")
^g::Invoker_Spell("EMP")
^a::Invoker_Spell("Tornado")
^s::Invoker_Spell("Alacrity")
^d::Invoker_Spell("DeafeningBlast")
^f::Invoker_Spell("SunStrike")
^z::Invoker_Spell("SpiritForge")
^r::Invoker_Spell("ChaosMeteor")

^1::Combo1()
^2::Combo2()

F12::ExitApp

; ========================================================================

Gui_Invoker(){
	
	Gui, +LastFound +AlwaysOnTop +ToolWindow -Caption
	Gui, Color, EEFFFF
	WinSet, TransColor, EEFFFF 225
	
	Width:= 64	
	GuiCommand:= ["w" Width " ys","w" Width],
	Path:= A_ScriptDir . "\img\"
	
	Gui, Add, Picture, % GuiCommand[2], % Path "Cold-Snap.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Tornado.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "EMP.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Ice-Wall.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Ghost-Walk.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Alacrity.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Chaos-Meteor.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Deafening-Blast.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Sun-Strike.png"
	Gui, Add, Picture, % GuiCommand[1], % Path "Forget-Spirit.png"
	
	Gui, Show, y40
	hwnd_Gui:= WinExist()
	WinSet, ExStyle, ^0x20, ahk_id %hwnd_Gui%
	
	return
}

Invoker_Spell(spell){
	
	Spells:= [ ["ColdSnap", 		"qqq"]
		,     ["GhostWalk", 	"qqw"]
		,     ["IceWall", 		"qqe"]
		,     ["EMP", 			"www"]
		,     ["Tornado", 		"wwq"]	
		,     ["Alacrity", 		"wwe"]
		,     ["DeafeningBlast", "qwe"]
		,     ["SunStrike", 	"eee"]
		,     ["SpiritForge", 	"eeq"]
		,     ["ChaosMeteor", 	"eew"] ]
	
	loop % Spells.Length(){
		if InStr(Spells[A_Index][1],spell){
			SendInput(Spells[A_Index][2] "r" states[i])
			Sendabiliti()
			return
		}
	}
}

Invoker_ChangeState(){
	i++
	(i=4) ? (i:= 1) : i
	SendInput(states[i])
	return
}

SendInput(hotkeys){
	SendInput, %hotkeys%
	return
}

Sendabiliti(){
    sleep, 100
	Send, d
	return
}

; ========================================================================

Combo1(){
	Send, wwq
	sleep, 100
	Send, r
	sleep, 100
	Send, d
	sleep, 100
	
	Send, www
	sleep, 600
	Send, r
	sleep, 100
	Send, d
	sleep, 100
	
	click down, Right
	sleep 100
	click up, right
	sleep 100
	
	Send, qqe
	sleep, 500
	Send, r
	sleep, 100
	Send, d
	sleep, 100
	
	sleep, 1000
	
	Send, qqq
	sleep, 600
	Send, r
	
	sleep, 100
	
	Send, d
	
	sleep, 600
	Send, eew
	sleep, 100
	Send, r
	sleep, 100
	Send, d
	sleep, 100
	
	Send, qwe
	sleep, 600
	Send, r
	sleep, 100
	Send, d
	sleep, 300
	
	Send, eeq
	sleep, 700
	Send, r
	sleep, 100
	Send, d
	sleep, 100
	
	Send, wwe
	sleep, 600
	Send, r
	sleep, 100
	Send, d
	sleep, 100
	
	Send, eee
	sleep, 600
	Send, r
	return
}

Combo2(){
	if (hotkeys1a = "Alt")
	{
	  Send {LAlt} & %hotkeys1b%
	}
	else
	{
	  Send, %hotkeys1a%
	}
	return
}