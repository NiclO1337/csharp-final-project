using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Orbit.Controllers.Api;

namespace Orbit.Tests.Controllers.Api;

// The security settings on the endpoints (X1, X3). The full request pipeline is tested in the integration tests (step 36)
public class StudyApiControllerTests
{
    [Fact]
    public void Controller_EveryEndpoint_RequiresLogin()
    {
        Assert.NotNull(typeof(StudyApiController).GetCustomAttribute<AuthorizeAttribute>());
        Assert.DoesNotContain(typeof(StudyApiController).GetMethods(), m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
    }

    // X3: the answer changes data, so it needs the antiforgery token
    [Fact]
    public void AnswerAsync_ChangesData_ValidatesAntiforgeryToken()
    {
        var answer = typeof(StudyApiController).GetMethod(nameof(StudyApiController.AnswerAsync));

        Assert.NotNull(answer);
        Assert.NotNull(answer.GetCustomAttribute<HttpPostAttribute>());
        Assert.NotNull(answer.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>());
    }
}
