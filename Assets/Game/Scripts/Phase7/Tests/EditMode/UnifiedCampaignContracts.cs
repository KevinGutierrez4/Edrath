using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;

namespace Edrath.Veldrath.Tests
{
    public sealed class UnifiedCampaignContracts
    {
        [TestCase(-1,false)][TestCase(0,true)][TestCase(3,true)][TestCase(5,true)][TestCase(6,false)]
        public void ResumeGateMatchesIntegratedEncounterBounds(int completed,bool valid)
        {
            var save=SaveData.AtRestPoint(PhaseSevenScenes.ReferenceId,"reference-entry");
            save.referenceWorld=new ReferenceWorldState{sceneId=save.sceneId,completedEncounters=completed};
            Assert.That(Bootstrap.IsWorldSnapshot(save),Is.EqualTo(valid));
            save.referenceWorld.sceneId="foreign";Assert.That(Bootstrap.IsWorldSnapshot(save),Is.False);
        }
        [Test] public void OldPrototypeIsNotSilentlyTreatedAsCampaign()
        {
            var save=SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId);
            Assert.That(Bootstrap.CanResume(new SaveLoadResult(SaveLoadStatus.Loaded,save)),Is.True);
            Assert.That(Bootstrap.CanResumeCampaign(new SaveLoadResult(SaveLoadStatus.Loaded,save)),Is.False);
            Assert.That(Bootstrap.IsWorldSnapshot(null),Is.False);
        }
    }
}
