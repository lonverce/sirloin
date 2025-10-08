using System;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Sirloin.Infrastructures;

public static class JsonPolymorphicHelper
{
    public static Type? GetBaseType(Type type, out JsonPolymorphicAttribute? polymorphicAttr)
    {
        var baseType = type;

        while (baseType != typeof(object))
        {
            var attr = baseType.GetCustomAttribute<JsonPolymorphicAttribute>(false);
            if (attr != null)
            {
                polymorphicAttr = attr;
                return baseType;
            }

            baseType = baseType.BaseType!;
        }

        polymorphicAttr = null;
        return null;
    }
}