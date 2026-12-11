using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ecourier.Tests.Conformance;

// Calls the SDK as a fixture says, through its public methods alone, and gives what came of the call in the form a
// fixture expects it.
internal static partial class Caller
{
    internal static async Task<JsonObject> CallAsync(string url, JsonObject fixture, string files)
    {
        using var client = new EcourierClient("test-api-key", url);
        try
        {
            return await CallAsync(client, fixture, files);
        }
        catch (TargetInvocationException failure) when (failure.InnerException is not null)
        {
            return await ErrorAsync(failure.InnerException);
        }
        catch (Exception failure) when (failure is not Mismatch)
        {
            return await ErrorAsync(failure);
        }
    }

    private static async Task<JsonObject> CallAsync(EcourierClient client, JsonObject input, string files)
    {
        if (input["request"] is JsonObject request)
        {
            return await RawAsync(client, request, files);
        }

        var operation = input["operation"]?.GetValue<string>();
        var call = input["call"]!.AsObject();
        var raw = call["raw"]?.GetValue<bool>() == true;
        (object Resource, string Name) target = operation switch
        {
            "companies.index" => (client.Companies, "List"),
            "companies.create" => (client.Companies, "CreateAsync"),
            "companies.update" => (client.Companies, "UpdateAsync"),
            "companies.delete" => (client.Companies, "DeleteAsync"),
            "companies.authorisation.pdf" => (client.Companies, "SubmitAuthorisationPdfAsync"),
            "companies.details" => (client.Companies, raw ? "GetAsync" : "FindAsync"),
            "participants.index" => (client.Participants, "List"),
            "participants.details" => (client.Participants, raw ? "GetAsync" : "FindAsync"),
            "participants.create" => (client.Participants, "CreateAsync"),
            "participants.update" => (client.Participants, "UpdateAsync"),
            "participants.delete" => (client.Participants, "DeleteAsync"),
            "lookupParticipant" => (client.Lookup, raw ? "GetAsync" : "FindParticipantAsync"),
            "documents.index" => (client.Documents, "List"),
            "documents.details" => (client.Documents, raw ? "GetAsync" : "FindAsync"),
            "documents.send-json" => (client.Documents, "SendJsonAsync"),
            "documents.send-xml" => (client.Documents, "SendXmlAsync"),
            "documents.get-xml" => (client.Documents, "ContentAsXmlAsync"),
            "documents.get-html" => (client.Documents, "RenderAsHtmlAsync"),
            "documents.get-pdf" => (client.Documents, "RenderAsPdfAsync"),
            "documents.mark-delivered" => (client.Documents, "MarkDeliveredAsync"),
            _ => throw new Mismatch("operation")
        };
        var method = target.Resource.GetType().GetMethod(target.Name)!;
        var args = Arguments(method, call["args"]!.AsObject(), files);
        var result = method.Invoke(target.Resource, args);
        if (result is Task task)
        {
            await task;
            if (method.ReturnType == typeof(Task))
            {
                return [];
            }

            result = method.ReturnType.GetProperty(nameof(Task<object>.Result))!.GetValue(task);
        }

        return await OutcomeAsync(result, call);
    }

    private static async Task<JsonObject> RawAsync(EcourierClient client, JsonObject request, string files)
    {
        var query = request["query"]?.AsObject().ToDictionary(item => item.Key, item =>
            item.Value is JsonArray array ? array.Deserialize<string[]>()! : [item.Value!.GetValue<string>()]);
        var headers = request["headers"]?.Deserialize<Dictionary<string, string>>();
        var json = request.ContainsKey("json") ? JsonSerializer.SerializeToElement(request["json"]) : default;
        var body = request["body"] is JsonObject source ?
            File.ReadAllBytes(Path.Combine(files, source["file"]!.GetValue<string>())) : null;
        using var response = await client.RequestAsync(request["method"]!.GetValue<string>(),
            request["path"]!.GetValue<string>(), query, headers, json, body);
        return new JsonObject { ["response"] = await ResponseAsync(response) };
    }

    private static object?[] Arguments(MethodInfo method, JsonObject args, string files)
    {
        var parameters = method.GetParameters();
        foreach (var item in args)
        {
            if (!parameters.Any(parameter => parameter.Name == item.Key &&
                parameter.ParameterType != typeof(CancellationToken)))
            {
                throw new Mismatch("call.args." + item.Key);
            }
        }

        return parameters.Select(parameter => args.TryGetPropertyValue(parameter.Name!, out var value)
            ? Bind(parameter.ParameterType, value, files, "call.args." + parameter.Name) : Type.Missing).ToArray();
    }

    private static object? Bind(Type type, JsonNode? value, string files, string path)
    {
        if (value is null)
        {
            return null;
        }

        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(byte[]))
        {
            var source = value.AsObject();
            foreach (var (name, _) in source)
            {
                if (name != "file")
                {
                    throw new Mismatch(path + "." + name);
                }
            }

            return File.ReadAllBytes(Path.Combine(files, source["file"]!.GetValue<string>()));
        }

        if (type.IsGenericType)
        {
            return ListArgument(type.GenericTypeArguments[0], value, files, path);
        }

        if (value is JsonObject fields)
        {
            return ModelArgument(type, fields, files, path);
        }

        if (type.Namespace == "Ecourier")
        {
            return Activator.CreateInstance(type, value.GetValue<string>());
        }

        return value.Deserialize(type);
    }

    private static Array ListArgument(Type item, JsonNode value, string files, string path)
    {
        JsonNode?[] values = value is JsonArray array ? array.ToArray() : [value];
        var result = Array.CreateInstance(item, values.Length);
        for (var index = 0; index < result.Length; index++)
        {
            result.SetValue(Bind(item, values[index], files, $"{path}[{index}]"), index);
        }

        return result;
    }

    private static object ModelArgument(Type type, JsonObject fields, string files, string path)
    {
        var model = Activator.CreateInstance(type)!;
        foreach (var (name, value) in fields)
        {
            var property = type.GetProperties().SingleOrDefault(field => JsonNamingPolicy.SnakeCaseLower
                .ConvertName(field.Name) == name) ?? throw new Mismatch(path + "." + name);
            property.SetValue(model, Bind(property.PropertyType, value, files, path + "." + name));
        }

        return model;
    }

    private static async Task<JsonObject> OutcomeAsync(object? result, JsonObject call)
    {
        if (result is EcourierPaginator<CompanyListItemData> companies)
        {
            return await PageAsync(companies, call);
        }

        if (result is EcourierPaginator<DocumentListItemData> documents)
        {
            return await PageAsync(documents, call);
        }

        if (result is EcourierPaginator<ParticipantData> participants)
        {
            return await PageAsync(participants, call);
        }

        if (result is HttpResponseMessage response)
        {
            using (response)
            {
                return new JsonObject { ["response"] = await ResponseAsync(response) };
            }
        }

        if (result is Stream stream)
        {
            using (stream)
            using (var buffer = new MemoryStream())
            {
                await stream.CopyToAsync(buffer);
                return new JsonObject { ["stream"] = Convert.ToBase64String(buffer.ToArray()) };
            }
        }

        return new JsonObject { ["result"] = Project(result) };
    }

    private static async Task<JsonObject> PageAsync<T>(EcourierPaginator<T> paginator, JsonObject call) where T : class
    {
        if (call["page"] is JsonNode number)
        {
            var page = await paginator.PageAsync(number.GetValue<int>());
            var data = new JsonObject
            {
                ["items"] = Project(page.Items),
                ["currentPage"] = page.CurrentPage,
                ["lastPage"] = page.LastPage,
                ["perPage"] = page.PerPage,
                ["total"] = page.Total
            };
            return new JsonObject { ["page"] = data };
        }

        var take = call["take"]?.GetValue<int>() ?? int.MaxValue;
        var items = new JsonArray();
        await using var cursor = paginator.Items().GetAsyncEnumerator();
        while (items.Count < take && await cursor.MoveNextAsync())
        {
            items.Add(Project(cursor.Current));
        }

        return new JsonObject { ["items"] = items };
    }

    private static JsonNode? Project(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is System.Collections.IEnumerable list && value is not string)
        {
            return new JsonArray(list.Cast<object?>().Select(Project).ToArray());
        }

        var type = value.GetType();
        if (type.Namespace != "Ecourier")
        {
            return JsonSerializer.SerializeToNode(value);
        }

        if (type.IsValueType)
        {
            return JsonValue.Create(value.ToString());
        }

        // The API writes the fields of a lookup in camel case, and those of every other type in snake case.
        var wire = type.Name.StartsWith("ParticipantLookup", StringComparison.Ordinal)
            ? JsonNamingPolicy.CamelCase : JsonNamingPolicy.SnakeCaseLower;
        var fields = new JsonObject();
        foreach (var field in type.GetProperties())
        {
            fields[wire.ConvertName(field.Name)] = Project(field.GetValue(value));
        }

        return fields;
    }

    private static async Task<JsonObject> ResponseAsync(HttpResponseMessage response)
    {
        var bytes = await response.Content.ReadAsByteArrayAsync();
        var result = new JsonObject { ["status"] = (int)response.StatusCode };
        try
        {
            result["json"] = JsonNode.Parse(bytes);
        }
        catch (JsonException)
        {
            // Callers can also receive non-JSON errors.
        }

        return result;
    }

    private static async Task<JsonObject> ErrorAsync(Exception failure)
    {
        if (failure.Message.Contains("test-api-key", StringComparison.Ordinal) ||
            failure.ToString().Contains("test-api-key", StringComparison.Ordinal))
        {
            throw new Mismatch("expect.error");
        }

        var name = failure.GetType().Name.Replace("Exception", "", StringComparison.Ordinal);
        var kind = failure is ArgumentException ? "invalid_argument" : name switch
        {
            "Ecourier" => "api",
            _ => JsonNamingPolicy.SnakeCaseLower.ConvertName(name)
        };
        var error = new JsonObject { ["type"] = kind, ["message"] = failure.Message };
        if (failure is EcourierException api)
        {
            error["status"] = api.Status;
            error["code"] = api.ErrorCode;
            error["response"] = await ResponseAsync(api.Response);
        }

        if (failure is UnexpectedResponseException unexpected)
        {
            error["response"] = await ResponseAsync(unexpected.Response);
        }

        Members(failure, error);
        return new JsonObject { ["error"] = error };
    }

    // What an error of one kind has beyond its message, each under the name a fixture has for it.
    private static void Members(Exception failure, JsonObject error)
    {
        if (failure is ValidationException validation)
        {
            error["fields"] = JsonSerializer.SerializeToNode(validation.Errors);
        }

        if (failure is RateLimitExceededException limited)
        {
            error["retryAfter"] = limited.RetryAfter;
            error["limit"] = limited.Limit;
            error["remaining"] = limited.Remaining;
            error["resetsAt"] = JsonSerializer.SerializeToNode(limited.ResetsAt);
        }

        if (failure is MissingResponseFieldException missing)
        {
            error["dataClass"] = missing.DataClass;
            error["field"] = missing.Field;
        }

        if (failure is InvalidResponseFieldException invalid)
        {
            error["dataClass"] = invalid.DataClass;
            error["field"] = invalid.Field;
        }
    }
}
