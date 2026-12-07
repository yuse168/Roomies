using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class CoplanarDedupTests
{
    [Test]
    public void SameWindingIsRemovedButReverseFaceRemains()
    {
        var mesh = new Mesh();
        try
        {
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 0, 2, 1 };
            var type = Type.GetType("RoomiesTownRebuild, Assembly-CSharp-Editor", true);
            var method = type.GetMethod("RemoveExactDuplicateTriangles", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(method, Is.Not.Null);
            method.Invoke(null, new object[] { mesh });
            Assert.That(mesh.triangles, Is.EqualTo(new[] { 0, 1, 2, 0, 2, 1 }));
        }
        finally { UnityEngine.Object.DestroyImmediate(mesh); }
    }
}
