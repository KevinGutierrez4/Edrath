const fs=require('fs');const base='.phase-work/Phase11/ExteriorIdentity/MonumentalScale';
for(const p of ['Assets/Game/Scripts/Phase11/Runtime/XalkoraMonumentalBackdrops.cs','Tools/Phase11/MonumentalEntrances/XalkoraMonumentalBackdrops.cs.txt']){
 const before=fs.readFileSync(p,'utf8'),needle='var temple=Instantiate(model,transform);temple.name="XalkoraMonumentalTemple";';if(!before.includes(needle))throw Error('Import transform source guard');
 if(p.startsWith('Assets/'))fs.writeFileSync(base+'/Before/TempleBeforeImportTransformFix.cs',before);
 fs.writeFileSync(p,before.replace(needle,'var temple=new GameObject("XalkoraMonumentalTemple");temple.transform.SetParent(transform,false);var geometry=Instantiate(model,temple.transform);geometry.name="AuthoredTempleGeometry";'));
}
for(const p of ['Assets/Game/Scripts/Phase11/Tests/EditMode/XalkoraMonumentalTempleTests.cs','Tools/Phase11/MonumentalEntrances/TempleTests.cs.txt']){
 let s=fs.readFileSync(p,'utf8');s=s.replace('Assert.That(measured.size.y,Is.InRange(55f,65f));','Assert.That(measured.size.y,Is.EqualTo(59.6f).Within(.1f));Assert.That(measured.size.z,Is.EqualTo(58.05f).Within(.1f));TestContext.WriteLine("Imported model rotation="+model.transform.localEulerAngles+" scale="+model.transform.localScale+" measured dimensions="+measured.size);');fs.writeFileSync(p,s);
}
const delivery='Tools/Phase11/MonumentalEntrances/Deliver.cjs';let s=fs.readFileSync(delivery,'utf8').replaceAll('f11-monumental-edit-04','f11-monumental-edit-05').replaceAll('EditMode04','EditMode05').replaceAll('Edit04:','Edit05:');fs.writeFileSync(delivery,s);
fs.writeFileSync(base+'/VisualReview.md','# Revisión de orientación y apoyo\n\nLas capturas editoriales de PlayMode02 mostraban el cuerpo del templo como una gran pared: el ensamble reemplazaba con identidad la rotación del prefab importado FBX. Se conserva ese transform dentro de un contenedor nuevo, y solo el contenedor se escala/alinea al terreno. Se añade auditoría de los ejes reales59.6m altura y58.05m profundidad. Captura inicial conservada en Captures/87591fd54ca5404cb74d0f93978a6f52/exterior-3.png. Corregir antes de compilar; volver a inspeccionar las vistas del ejecutable.\n');
console.log('Authored FBX import transform preserved inside scenic wrapper.');
