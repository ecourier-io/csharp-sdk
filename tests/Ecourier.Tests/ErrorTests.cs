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
            new RateLimitExceededException("message", response, "code"),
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
        var unexpected = new UnexpectedResponseException("unreadable", response, cause);
        Assert.IsTrue(network.Message == "network" && network.InnerException == cause, "network cause");
        Assert.IsTrue(unexpected.InnerException == cause && unexpected.Message == "unreadable", "unexpected cause");
        Assert.IsTrue(unexpected.Response == response, "unexpected response");
    }

    [TestMethod]
    public void TestCallerConstructsMissingFieldError()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        UnexpectedResponseException error = new MissingResponseFieldException("Page", "meta", response);
        var missing = Assert.IsInstanceOfType<MissingResponseFieldException>(error);
        Assert.IsTrue(missing.DataClass == "Page" && missing.Field == "meta", "missing field");
        Assert.AreSame(response, error.Response);
        Assert.Contains("Page.meta", error.Message);
    }

    [TestMethod]
    public void TestCallerConstructsInvalidFieldError()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        var cause = new FormatException();
        UnexpectedResponseException error = new InvalidResponseFieldException("Page", "meta.total", response, cause);
        var invalid = Assert.IsInstanceOfType<InvalidResponseFieldException>(error);
        Assert.IsTrue(invalid.DataClass == "Page" && invalid.Field == "meta.total", "invalid field");
        Assert.AreSame(response, error.Response);
        Assert.AreSame(cause, error.InnerException);
        Assert.Contains("Page.meta.total", error.Message);
    }

    [TestMethod]
    public void TestRateLimitErrorReadsTheHeadersOfItsResponse()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.Add("Retry-After", "42");
        response.Headers.Add("X-RateLimit-Limit", "300");
        response.Headers.Add("X-RateLimit-Remaining", "7");
        response.Headers.Add("X-RateLimit-Reset", "1796979642");
        var error = new RateLimitExceededException("message", response);
        Assert.AreEqual(42, error.RetryAfter);
        Assert.AreEqual(300, error.Limit);
        Assert.AreEqual(7, error.Remaining);
        Assert.AreEqual(new DateTimeOffset(2026, 12, 11, 9, 0, 42, TimeSpan.Zero), error.ResetsAt);
    }

    [TestMethod]
    public void TestRateLimitErrorWithoutHeadersHasEmptyMembers()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        var error = new RateLimitExceededException("message", response);
        Assert.IsTrue(error.RetryAfter is null && error.Limit is null && error.Remaining is null, "a number");
        Assert.IsNull(error.ResetsAt);
    }

    [TestMethod]
    public void TestRateLimitHeaderBoundsAreIndependent()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("Retry-After", "2147483647");
        response.Headers.Add("X-RateLimit-Limit", "2147483648");
        response.Headers.Add("X-RateLimit-Remaining", "2147483647");
        response.Headers.Add("X-RateLimit-Reset", "253402300799");
        var error = new RateLimitExceededException("message", response);
        Assert.AreEqual(int.MaxValue, error.RetryAfter);
        Assert.IsNull(error.Limit);
        Assert.AreEqual(int.MaxValue, error.Remaining);
        Assert.AreEqual(DateTimeOffset.MaxValue.ToUnixTimeSeconds(), error.ResetsAt?.ToUnixTimeSeconds());
        Assert.AreEqual("2147483648", error.Response.Headers.GetValues("X-RateLimit-Limit").Single());
    }

    // A number of digits alone that the member's type cannot hold leaves the member empty, and raises nothing.
    [TestMethod]
    [DataRow("Retry-After", "2147483648")]
    [DataRow("X-RateLimit-Limit", "99999999999999999999")]
    [DataRow("X-RateLimit-Reset", "253402300800")]
    public void TestRateLimitHeaderBeyondItsTypeIsEmpty(string header, string value)
    {
        using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        Assert.IsTrue(response.Headers.TryAddWithoutValidation(header, value), header);
        var error = new RateLimitExceededException("message", response);
        Assert.IsTrue(error.RetryAfter is null && error.Limit is null && error.Remaining is null, "a number");
        Assert.IsNull(error.ResetsAt);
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
