using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace Landing.RulesTests
{
    public class AssetLinkTests
    {
        [Test]
        public void ResolveExternalReferencesInRenderSettingsScenesAndMaterials()
        {
            var links = new Regex(@"\{fileID: -?\d+, guid: ([a-f0-9]{32}),");
            var visited = new HashSet<string>();
            var missing = new List<string>();
            string settings = Path.Combine("Assets", "Settings");

            foreach (string file in Directory.EnumerateFiles("Assets", "*", SearchOption.AllDirectories))
            {
                string extension = Path.GetExtension(file);
                bool isSettings = extension == ".asset" && Path.GetDirectoryName(file) == settings;

                if (isSettings == false && extension != ".unity" && extension != ".mat" && extension != ".prefab")
                {
                    continue;
                }

                string text = File.ReadAllText(file);

                if (text.Contains("m_Script: {fileID: 0}"))
                {
                    missing.Add(file + " has an unbound script.");
                }

                foreach (Match match in links.Matches(text))
                {
                    string guid = match.Groups[1].Value;

                    if (guid.StartsWith("0000000000000000") || visited.Add(guid) == false)
                    {
                        continue;
                    }

                    if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))
                    {
                        missing.Add(file + " points to a missing asset " + guid);
                    }
                }
            }

            Assert.That(visited, Is.Not.Empty);
            Assert.That(missing, Is.Empty, string.Join("\n", missing));
        }
    }
}
