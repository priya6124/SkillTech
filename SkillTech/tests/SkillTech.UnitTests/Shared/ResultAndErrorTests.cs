using SkillTech.Server.Shared.Clock;
using SkillTech.Server.Shared.Errors;
using SkillTech.Server.Shared.Results;

namespace SkillTech.UnitTests.Shared;

public class ResultAndErrorTests
{
    [Fact]
    public void SuccessResult_ShouldHaveIsSuccessTrue_AndNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(AppError.None, result.Error);
    }

    [Fact]
    public void FailureResult_ShouldHaveIsFailureTrue_AndExpectedError()
    {
        var error = AppError.Conflict(ErrorCodes.SlotUnavailable, "Slot is already booked.");
        var result = Result.Failure<string>(error);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(ErrorCodes.SlotUnavailable, result.Error.Code);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void SystemClock_ShouldReturnUtcTime()
    {
        var clock = new SystemClock();
        Assert.Equal(TimeSpan.Zero, clock.UtcNow.Offset);
    }
}
