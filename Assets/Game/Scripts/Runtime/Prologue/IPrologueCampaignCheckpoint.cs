using Edrath.Persistence;
namespace Edrath.Prologue
{
    public interface IPrologueCampaignCheckpoint
    {bool Ready{get;} bool IsCampaign{get;} SaveData CaptureSnapshot();SaveData CapturePrologueArrival();}
}
