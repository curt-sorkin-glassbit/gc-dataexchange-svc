using System;
using System.Text.Json;


namespace gb.models.extensions
{

    public static class JsonExtensions
    {

       public static string ToJsonString<T>(this T obj)
        {
            return JsonSerializer.Serialize(obj);

        }

        public static T? FromJsonString<T>(this string jsonStringObj)
        {
            return JsonSerializer.Deserialize<T>(jsonStringObj);
        }

    }


}