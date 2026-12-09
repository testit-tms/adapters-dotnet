using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Tms.Adapter.Core.Utils;

public static class HtmlEscapeUtils
{
    private const string NoEscapeHtmlEnvVar = "NO_ESCAPE_HTML";
    private static readonly HashSet<string> NoEscapePropertyNames = new(StringComparer.Ordinal)
    {
        "ExternalId",
        "AutoTestExternalId"
    };

    // Aligned with adapters-java HtmlEscapeUtils: real HTML tags only
    // (<tag>, </tag>, <!--...>, <!DOCTYPE...>), not comparisons like "a < b" / NUnit "<5>".
    private static readonly Regex HtmlTagPattern = new(
        @"<[a-zA-Z!/][^<>""']*(?:""[^""]*""[^<>""']*|'[^']*'[^<>""']*)*>",
        RegexOptions.Compiled);

    private static readonly Regex LessThanPattern = new("<", RegexOptions.Compiled);
    private static readonly Regex GreaterThanPattern = new(">", RegexOptions.Compiled);

    /// <summary>
    /// Escapes HTML tags to prevent XSS attacks.
    /// Escapes all &lt; / &gt; only when at least one HTML tag is detected (same as Java).
    /// </summary>
    public static string? EscapeHtmlTags(string? text)
    {
        if (text == null)
        {
            return null;
        }

        if (!HtmlTagPattern.IsMatch(text))
        {
            return text;
        }

        var result = LessThanPattern.Replace(text, "&lt;");
        return GreaterThanPattern.Replace(result, "&gt;");
    }

    /// <summary>
    /// Escapes HTML tags in all string properties of an object using reflection.
    /// Disabled when NO_ESCAPE_HTML=true.
    /// </summary>
    public static T? EscapeHtmlInObject<T>(T? obj)
    {
        return EscapeHtmlInObject(obj, new HashSet<object>(ReferenceEqualityComparer.Instance));
    }

    /// <summary>
    /// Escapes HTML tags in all string properties of objects in a list.
    /// Also handles <see cref="List{String}"/>.
    /// Disabled when NO_ESCAPE_HTML=true.
    /// </summary>
    public static List<T>? EscapeHtmlInObjectList<T>(List<T>? list)
    {
        return EscapeHtmlInObjectList(list, new HashSet<object>(ReferenceEqualityComparer.Instance));
    }

    private static T? EscapeHtmlInObject<T>(T? obj, HashSet<object> visited)
    {
        if (obj == null)
        {
            return default;
        }

        var noEscapeHtml = Environment.GetEnvironmentVariable(NoEscapeHtmlEnvVar);
        if ("true".Equals(noEscapeHtml, StringComparison.OrdinalIgnoreCase))
        {
            return obj;
        }

        if (obj is string)
        {
            return obj;
        }

        var type = obj.GetType();
        if (!IsSimpleType(type) && !visited.Add(obj))
        {
            return obj;
        }

        try
        {
            ProcessProperties(obj, type, visited);
        }
        catch (Exception)
        {
            // Silently ignore reflection errors
        }
        finally
        {
            if (!IsSimpleType(type))
            {
                visited.Remove(obj);
            }
        }

        return obj;
    }

    private static List<T>? EscapeHtmlInObjectList<T>(List<T>? list, HashSet<object> visited)
    {
        if (list == null)
        {
            return null;
        }

        var noEscapeHtml = Environment.GetEnvironmentVariable(NoEscapeHtmlEnvVar);
        if ("true".Equals(noEscapeHtml, StringComparison.OrdinalIgnoreCase))
        {
            return list;
        }

        if (list.Count == 0)
        {
            return list;
        }

        ProcessList(list, visited);
        return list;
    }

    private static void ProcessProperties(object obj, Type type, HashSet<object> visited)
    {
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        foreach (var property in properties)
        {
            try
            {
                if (!property.CanRead || !property.CanWrite)
                    continue;

                if (NoEscapePropertyNames.Contains(property.Name))
                    continue;

                var value = property.GetValue(obj);

                if (value is string stringValue)
                {
                    property.SetValue(obj, EscapeHtmlTags(stringValue));
                }
                else if (value is IList list && list.Count > 0)
                {
                    ProcessList(list, visited);
                }
                else if (value != null && !IsSimpleType(value.GetType()))
                {
                    EscapeHtmlInObject(value, visited);
                }
            }
            catch (Exception)
            {
                // Silently ignore reflection errors for individual properties
            }
        }
    }

    private static void ProcessList(IList list, HashSet<object> visited)
    {
        if (list.Count == 0)
            return;

        var firstElement = list[0];

        if (firstElement is string)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] is string stringElement)
                {
                    list[i] = EscapeHtmlTags(stringElement);
                }
            }
        }
        else if (firstElement != null)
        {
            foreach (var item in list)
            {
                EscapeHtmlInObject(item, visited);
            }
        }
    }

    private static bool IsSimpleType(Type type)
    {
        return type.IsPrimitive ||
               type.IsEnum ||
               type == typeof(string) ||
               type == typeof(decimal) ||
               type == typeof(DateTime) ||
               type == typeof(DateTimeOffset) ||
               type == typeof(TimeSpan) ||
               type == typeof(Guid) ||
               type == typeof(Uri) ||
               type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>);
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceEqualityComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
