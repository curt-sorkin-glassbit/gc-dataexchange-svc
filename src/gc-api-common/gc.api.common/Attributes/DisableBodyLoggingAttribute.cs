using System;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class DisableBodyLoggingAttribute : Attribute
{
    // No logic needed here, it's just a marker!
}