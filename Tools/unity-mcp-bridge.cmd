@echo off
rem Wrapper to launch the Unity MCP bridge PowerShell script.  The repo path
rem contains a space ("Dark Brine_Rot"), and PowerShell rejects `-File "<path>"`
rem when the path is unquoted relative to the rest of the args.  Wrapping in a
rem .cmd lets us keep all quoting inside one safe layer.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "C:\Users\User\unity\Dark Brine_Rot\Tools\unity-mcp-bridge.ps1"