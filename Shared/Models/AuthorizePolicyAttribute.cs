namespace Shared.Models;

using System;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class AuthorizePolicyAttribute : Attribute
{
    public string PolicyName { get; }
    public AuthorizePolicyAttribute(string policyName) => PolicyName = policyName;
}