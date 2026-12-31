using ConversationEngine.ConversationScheme;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
namespace ConversationEngine.GameHelper
{
    public class FunctionHelper
    {
        public void ExecuteFunction(ConversationFunction function)
        {
            if (function == null || string.IsNullOrWhiteSpace(function.MethodName)) return;
            Type type = this.GetType();
            MethodInfo method = type.GetMethod(function.MethodName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (method == null)
            {
                Debug.LogWarning($"Method '{function.MethodName}' not found.");
                return;
            }
            ParameterInfo[] parameterInfos = method.GetParameters();
            List<ParameterItem> inputParameters = function.Parameters ?? new List<ParameterItem>();
            if (parameterInfos.Length != inputParameters.Count)
            {
                Debug.LogWarning($"Number of parameters does not match the method '{function.MethodName}'.");
                return;
            }
            object[] parameters = new object[parameterInfos.Length];
            for (int i = 0; i < parameterInfos.Length; i++)
            {
                ParameterInfo paramInfo = parameterInfos[i];
                string paramName = paramInfo.Name;
                ParameterItem paramItem = inputParameters.Find(p => p.Key == paramName);
                if (paramItem != null)
                {
                    try
                    {
                        parameters[i] = Convert.ChangeType(paramItem.Value, paramInfo.ParameterType);
                    }
                    catch (Exception)
                    {
                        Debug.LogWarning($"Could not convert parameter '{paramName}' to type '{paramInfo.ParameterType}'.");
                        return;
                    }
                }
                else
                {
                    Debug.LogWarning($"Missing parameter '{paramName}' in the dictionary for method '{function.MethodName}'.");
                    return;
                }
            }
            method.Invoke(this, parameters);
        }
        public void MyMethod(string name, int age)
        {
            Console.WriteLine($"Name: {name}, Age: {age}");
        }
    }
}