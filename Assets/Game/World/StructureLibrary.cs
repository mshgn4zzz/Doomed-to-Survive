using System;
using System.Collections.Generic;
using UnityEngine;

namespace Landing.World
{
    public class StructureLibrary : IDisposable
    {
        private readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();

        public StructureLibrary(FieldRig rig)
        {
            Plain = Resources.Load<Material>("Structures/Fixtures");
            var selected = Resources.Load<Material>("Structures/Selected");

            if (Plain == null || selected == null)
            {
                throw new MissingReferenceException("The two fixture materials are required.");
            }

            Accent = new Material(selected);
            Accent.SetColor("_Ink", rig.Outline);
            Accent.SetFloat("_Weight", 1);
        }

        public Material Plain { get; }
        public Material Accent { get; }

        public Mesh Load(string key)
        {
            if (_meshes.TryGetValue(key, out Mesh model))
            {
                return model;
            }

            model = Resources.Load<Mesh>("Structures/" + key);

            if (model == null)
            {
                throw new MissingReferenceException("Missing Sculta mesh: " + key);
            }

            _meshes.Add(key, model);
            return model;
        }

        public Transform Install(string key, Transform parent, int layer)
        {
            var item = new GameObject(key, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(parent, false);
            item.layer = layer;
            item.GetComponent<MeshFilter>().sharedMesh = Load(key);
            item.GetComponent<MeshRenderer>().sharedMaterial = Plain;
            return item.transform;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(Accent);
        }
    }
}
