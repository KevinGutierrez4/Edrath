const fs=require('fs'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));const f='Assets/Game/Scripts/Phase11/Runtime/XalkoraMapArt.cs',backup='Docs/Phase11/Before/RichInteriors/XalkoraMapArt.cs';if(fs.existsSync(backup))throw Error('Backup exists');fs.mkdirSync(path.dirname(backup),{recursive:true});fs.copyFileSync(f,backup);let s=fs.readFileSync(f,'utf8');s=s.replace('DressRoom(id,offset);DressEntrance(id);','DressRoom(id,offset);DressRoomRich(id,offset);DressEntrance(id);');
s=s.replace('void LightAt(Vector3 local',`void DressRoomRich(int id,Vector3 offset)
        {
            // Rings close the editorial horizon without occupying the accepted motor routes.
            for(int side=0;side<4;side++)for(int j=0;j<19;j++)
            {
                float along=-48+j*5.5f;var p=side==0?new Vector3(-48,0,along+40):side==1?new Vector3(48,0,along+40):side==2?new Vector3(along,0,-10):new Vector3(along,0,100);
                if(Clearance(p,id)<7)continue;p.y=Height(p,id);var at=offset+p;
                if(id==1){Fit("RockCluster",at,Range(7,12),Range(0,360));for(int crystal=0;crystal<3;crystal++)Crystal(at+new Vector3(Range(-2,2),0,Range(-2,2)),Range(3,7),j+crystal);}
                else if(id==2){Mushroom(at,Range(9,14),j%3==0?cap:capBlue);Canopy(at+Vector3.up*5,24,2.5f,.6f,leaf);}
                else{Fit(id==3&&j%3==0?"RuinedPillars":"TreeBroad",at,Range(11,17),Range(0,360));Canopy(at+Vector3.up*12,220,3,5.5f,leaf);Vine(at+new Vector3(1,10,0),7,j);}
            }
            for(int cluster=0;cluster<270;cluster++)
            {
                var p=new Vector3(Range(-45,45),0,Range(-7,96));float clearance=Clearance(p,id);if(clearance<4.8f)continue;p.y=Height(p,id);var at=offset+p;
                Canopy(at+Vector3.up*.12f,Range(0,1)>.5f?12:20,Range(.7f,1.7f),.2f,cluster%3==0?leafLight:leaf);
                if(cluster%6==0){if(id==1)Crystal(at,Range(1,3.5f),cluster);else if(id==2)for(int m=0;m<4;m++)Mushroom(at+new Vector3(Range(-1,1),0,Range(-1,1)),Range(.3f,1.2f),cluster%2==0?cap:capBlue);else Fit(cluster%12==0?"StoneRubble":"MossRock",at,Range(.4f,1.3f),Range(0,360));}
                if(cluster%25==0&&clearance>9){if(id==2)Mushroom(at,Range(5,8),cluster%2==0?cap:capBlue);else if(id==1)Fit("RockCluster",at,Range(4,7),Range(0,360));else{Fit("TreeSlender",at,Range(9,14),Range(0,360));Canopy(at+Vector3.up*9,150,2.5f,3.5f,leaf);}}
            }
            for(int bay=0;bay<7;bay++)
            {
                var p=offset+new Vector3(bay%2==0?-27:27,1,8+bay*12);LightAt(p,id==2?new Color(.38f,.18f,.62f):id==1?new Color(.32f,.65f,.25f):new Color(.3f,.45f,.18f),2.1f,12);
                if(id==3){Fit("Column",p+Vector3.up*-1,Range(5,7),Range(-8,8));Fit("StoneRubble",p+new Vector3(-2,-1,2),1.3f,Range(0,360));}
            }
            if(id==0||id==3)CeremonialArch(offset+new Vector3(0,0,5),id);
            // Separate low veils and soft floating spores supply depth between the set pieces.
            for(int veil=0;veil<6;veil++){var p=offset+new Vector3(veil%2==0?-12:12,.5f+veil*.05f,10+veil*13);MeshObject("DungeonGroundMist_"+id,new[]{p+new Vector3(-10,0,-4),p+new Vector3(-10,0,4),p+new Vector3(10,0,4),p+new Vector3(10,0,-4)},new[]{0,1,2,0,2,3},new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},null,mist);}
        }
        void LightAt(Vector3 local`);
fs.writeFileSync(f,s);console.log('Distinct layered dungeon perimeters and grouped understory added.');
