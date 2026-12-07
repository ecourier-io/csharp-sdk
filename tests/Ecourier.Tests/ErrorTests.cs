using System.Net;

namespace Ecourier.Tests;

[TestClass]
internal sealed class ErrorTests
{
    [TestMethod]
    public void TestCallerConstructsEveryError()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.Conflict);
        var fields = new Dictionary<string, IReadOnlyList<string>> { ["address"] = ["missing"] };
        var validation = new ValidationException("message", response, "code", fields);
        EcourierException[] errors =
        [
            new EcourierException("message", response, "code"),
            new BadRequestException("message", response, "code"),
            new AuthenticationException("message", response, "code"),
            new ForbiddenException("message", response, "code"),
            new PaymentRequiredException("message", response, "code"),
            new NotFoundException("message", response, "code"),
            new GoneException("message", response, "code"),
            new FailedDependencyException("message", response, "code"),
            validation,
        ];
        foreach (var error in errors)
        {
            Assert.IsTrue(error.Message == "message" && error.Response == response && error.Status == 409 &&
                error.ErrorCode == "code", error.GetType().Name);
        }

        Assert.IsTrue(validation.Errors["address"][0] == "missing", "field errors");
        var cause = new IOException();
        var network = new NetworkException("network", cause);
        var invalid = new InvalidResponseException("unreadable", response, cause);
        var missing = new MissingResponseFieldException("Page", "meta");
        Assert.IsTrue(network.Message == "network" && network.InnerException == cause, "network cause");
        Assert.IsTrue(invalid.InnerException == cause && invalid.Message == "unreadable", "invalid response cause");
        Assert.IsTrue(invalid.Response == response, "invalid response");
        Assert.IsTrue(missing.DataClass == "Page" && missing.Field == "meta", "missing field");
    }

    [TestMethod]
    public async Task TestValidationWithoutFieldErrors()
    {
        foreach (var json in new[] { "{}", """{"errors":[]}""" })
        {
            await using var server = LocalServer.WithBody(json, 422);
            using var client = new EcourierClient("key", server.Address);
            var error = await Assert.ThrowsAsync<ValidationException>(() => client.Companies.FindAsync("example"));
            Assert.IsTrue(error.Errors.Count == 0, "unexpected validation fields");
        }
    }
}
