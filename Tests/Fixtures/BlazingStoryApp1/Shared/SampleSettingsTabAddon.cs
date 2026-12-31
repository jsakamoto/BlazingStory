using BlazingStory.Addons;

namespace BlazingStoryApp1.Shared;

public class SampleSettingsTabAddon : IAddon
{
    public void Initialize(IAddonBuilder builder)
    {
        builder.AddSettingsTab<SampleSettingsTab>(order: 100, name: "sample", caption: "Sample Tab");
    }
}
