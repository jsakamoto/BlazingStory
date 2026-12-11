using BlazingStory.E2E.Test._Fixtures;

// Intentionally in the namespace of the test classes, so that it covers all of them.
namespace BlazingStory.E2E.Test;

[SetUpFixture]
internal class E2ETestSetUp
{
    [OneTimeTearDown]
    public async Task OneTimeTearDown() => await SharedPublishedApp.DisposeAllAsync();
}
