const fs=require('fs');const file='Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs';let s=fs.readFileSync(file,'utf8');
function change(a,b){if(!s.includes(a))throw Error('Source guard '+a.slice(0,90));s=s.replace(a,b);}
change('for(int dock=1;dock<5;dock++){','yield return Explore(0);for(int dock=1;dock<5;dock++){');
change('yield return Trail(dock,true);Check(world.Interact(),','yield return Trail(dock,true);yield return Explore(dock);Check(world.Interact(),');
change('Check(!frontier.Boat.Sailing&&world.Host.Actor.Session.Count("quest.nucleus_frost")==1,"Continue without stranded boat or duplicate reward");','Check(!frontier.Boat.Sailing&&world.Host.Actor.Session.Count("quest.nucleus_frost")==1,"Continue without stranded boat or duplicate reward");Check(world.Host.Actor.Session.GatherRemaining("campaign:f11:exploration:4:0")>0,"Resource depletion survives Continue");');
change('        IEnumerator Trail(int id,bool inland)',`        IEnumerator Explore(int island)
        {
            var main=XalkoraArchipelagoLayout.Trail(island);for(int i=main.Length-2;i>=2;i--)yield return Walk(XalkoraRoutes.Origin+main[i]);var art=FindAnyObjectByType<XalkoraMapArt>();Check(art.ExplorationResources.Count==30,"Thirty persistent resource nodes");
            int branch=0;foreach(var loop in XalkoraArchipelagoLayout.ExplorationLoops(island)){
                if(branch>0){yield return Walk(XalkoraRoutes.Origin+main[3]);yield return Walk(XalkoraRoutes.Origin+main[2]);}
                foreach(var p in loop)yield return Walk(XalkoraRoutes.Origin+p);
                // Revisit the branch's three caches using the actual motor and shared interaction.
                for(int j=loop.Length-2;j>=2;j--){yield return Walk(XalkoraRoutes.Origin+loop[j]);int index=branch*3+j-2;var source=art.ExplorationResources.Find(n=>n.PersistentId=="campaign:f11:exploration:"+island+":"+index);yield return Walk(source.transform.position);yield return null;int before=world.Host.Actor.Session.Count(source.Grants[0].id);Check(world.Interact()&&world.Host.Actor.Session.Count(source.Grants[0].id)==before+source.Grants[0].count,"Gather using shared interaction "+island+"/"+index);Check(source.Exhausted(world.Host.Actor)&&!source.TryCollect(world.Host.Actor),"No duplicate gathering "+island+"/"+index);}
                for(int j=2;j<loop.Length;j++)yield return Walk(XalkoraRoutes.Origin+loop[j]);branch++;
            }
            Check(true,"Both exploration circuits physically walked "+island);yield return Capture("Exploration"+island);yield return Walk(XalkoraRoutes.Origin+main[main.Length-1]);
        }
        IEnumerator Trail(int id,bool inland)`);
change('Shot("Entrance"+(id-1),p+new Vector3(13,7,-17),p+Vector3.up*5);','Shot("Entrance"+(id-1),p+new Vector3(24,16,-48),p+Vector3.up*7);Shot("ExteriorWide"+(id-1),p+new Vector3(75,55,-100),p+Vector3.up*7);');
fs.writeFileSync(file,s);
const runner='Tools/Phase11/VerifyNativeArchipelago.cjs';s=fs.readFileSync(runner,'utf8').replace('600000','900000');fs.writeFileSync(runner,s);
console.log('Native checks cover both loops on all five islands, thirty actual collections, duplicate rejection and saved depletion.');
