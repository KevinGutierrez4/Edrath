using System.Linq;
using Edrath.StudioMap.Editor;
using NUnit.Framework;
using UnityEngine;
namespace Edrath.StudioMap.Tests
{
    public sealed class FirstLamentOrganicTests
    {
        [Test]public void MainRoomsHaveMeasuredCurvedPerimetersRatherThanEightChamferedCorners()
        {
            foreach(var area in FirstLamentArchitectureAuthor.OrganicPlan().Where(a=>new[]{"Entry","Mural","Sap","Guardian"}.Contains(a.Name)))
            {Assert.That(area.Points.Length,Is.GreaterThan(60),area.Name);float max=Enumerable.Range(0,area.Points.Length).Max(i=>Vector2.Distance(area.Points[i],area.Points[(i+1)%area.Points.Length]));Assert.That(max,Is.LessThan(1.1f),area.Name);}
        }
        [Test]public void CanonicalMechanismsRestAndFightCentresRemainInsideTheNewFloorUnion()
        {
            var plan=FirstLamentArchitectureAuthor.OrganicPlan();var points=new[]{new Vector2(0,4),new Vector2(-9,26),new Vector2(-20,32),new Vector2(-8,35),new Vector2(0,37),new Vector2(8,35),new Vector2(0,44),new Vector2(0,60),new Vector2(0,77),new Vector2(0,96)};
            foreach(var p in points)Assert.That(plan.Any(a=>FirstLamentArchitectureAuthor.Inside(p,a.Points)),Is.True,p.ToString());
        }
    }
}
