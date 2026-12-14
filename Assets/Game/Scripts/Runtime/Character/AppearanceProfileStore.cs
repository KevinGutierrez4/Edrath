using System.IO;
using Edrath.Persistence;
using Edrath.SceneFlow;
using UnityEngine;

namespace Edrath.Character
{
    // Atomic v1 serializer and backup; profile is independent of progress.
    public static class AppearanceProfileStore
    {
#if UNITY_EDITOR
        public static string TestRoot { get; set; }
#endif
        public static SaveStore Open()
        {
            string root=Bootstrap.PersistenceRootOverride??Edrath.Core.GameIdentity.PersistentRoot;
#if UNITY_EDITOR
            if(!string.IsNullOrEmpty(Bootstrap.TestPersistenceRoot))root=Bootstrap.TestPersistenceRoot;
            if(!string.IsNullOrEmpty(TestRoot))root=TestRoot;
#endif
            return new SaveStore(Path.Combine(root,"Appearance","profile.json"));
        }
        public static CharacterIdentity Load()
        {
            var result=Open().Load();return result.Success&&result.Data.character!=null?result.Data.character.Copy():new CharacterIdentity();
        }
        public static void Save(CharacterIdentity identity)
        {
            identity.Validate();var data=SaveData.AtRestPoint("appearance-profile","local");data.character=identity.Copy();Open().Save(data);
        }
    }
}
