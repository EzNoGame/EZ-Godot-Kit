using System;
using Godot;

namespace EZBootLoader.BootLoader;

/// <summary>
/// the loading screen must inherit from this class. <br/>
/// </summary>
public abstract partial class AbstractLoadingScreen : Control
{
    [Signal]
    public delegate void OnFadeInAnimationCompleteEventHandler();

    [Signal]
    public delegate void OnFadeOutAnimationCompleteEventHandler();
    
    public abstract void ShowLoadingScreen();
    public abstract void HideLoadingScreen();
}