using Microsoft.AspNetCore.Mvc;
using Moq;
using Tractus.Controllers;
using Tractus.Domain;
using Tractus.Dtos;
using Tractus.Services;

namespace Tractus.Tests.Controllers;

/* Unit-style controller tests — ExerciseController is instantiated directly with a
 * Mock<IExerciseService>. No HTTP pipeline, no DI container, no middleware of any kind:
 * the [Authorize]/[Authorize(Roles = "ADMIN")] attributes on these very actions are
 * completely inert here, because nothing in this test ever asks ASP.NET Core to evaluate
 * them — attributes are metadata the *authorization middleware* reads, and there is no
 * such middleware in this call path at all. That's not a gap in these tests; it's the
 * reason Tractus.Tests/Integration/ExerciseAuthorizationTests.cs exists as a completely
 * separate test, going through the real pipeline specifically to prove what these
 * tests structurally cannot. See CreateAsync_NeverChecksAuthorization below for a test
 * that makes that point directly, not just in a comment. */
public class ExerciseControllerTests
{
    private readonly Mock<IExerciseService> exerciseServiceMock = new();
    private readonly ExerciseController controller;

    public ExerciseControllerTests()
    {
        controller = new ExerciseController(exerciseServiceMock.Object);
    }

    private static Exercise SampleExercise(Guid id) =>
        new(id, "Goblet Squat", "Squat", "Squat", "Quadriceps", MovementPredictability.Controlled);

    [Fact]
    public async Task GetAll_ReturnsOkWithMappedExercises()
    {
        var exercise = SampleExercise(Guid.NewGuid());
        exerciseServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync([exercise]);

        var result = await controller.GetAll(category: null, movementPattern: null);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var responses = Assert.IsAssignableFrom<IEnumerable<ExerciseResponse>>(okResult.Value);
        var response = Assert.Single(responses);
        Assert.Equal(exercise.Id, response.Id);
        Assert.Equal("Goblet Squat", response.Name);
    }

    [Fact]
    public async Task GetById_WhenNotFound_ReturnsNotFound()
    {
        exerciseServiceMock.Setup(s => s.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Exercise?)null);

        var result = await controller.GetById(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result.Result);
    }

    /* NOTE (phase-15): this test calls Create() directly, with a Mock<IExerciseService>
     * standing in for the real service — and it succeeds, unconditionally, regardless of
     * any role. There is no fake caller identity here at all, admin or otherwise,
     * because [Authorize(Roles = "ADMIN")] is never evaluated in this call path — a unit
     * test built this way could never fail on authorization even if the real attribute
     * were deleted from ExerciseController entirely. That's the concrete gap
     * Tractus.Tests/Integration/ExerciseAuthorizationTests.cs exists to close. */
    [Fact]
    public async Task CreateAsync_NeverChecksAuthorization()
    {
        var request = new ExerciseRequest("Goblet Squat", "Squat", "Squat", "Quadriceps", MovementPredictability.Controlled);
        exerciseServiceMock.Setup(s => s.AddAsync(It.IsAny<Exercise>())).Returns(Task.CompletedTask);

        var result = await controller.Create(request);

        Assert.IsType<CreatedAtActionResult>(result.Result);
        exerciseServiceMock.Verify(s => s.AddAsync(It.IsAny<Exercise>()), Times.Once);
    }
}
