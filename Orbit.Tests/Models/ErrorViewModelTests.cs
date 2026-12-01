using Orbit.Models;

namespace Orbit.Tests.Models;

public class ErrorViewModelTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("00-abc-01", true)]
    public void ShowRequestId_DependsOnRequestId_ShowsOnlyWhenPresent(string? requestId, bool expected)
    {
        var model = new ErrorViewModel { RequestId = requestId };

        Assert.Equal(expected, model.ShowRequestId);
    }
}
