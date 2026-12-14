using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using Rootbound.Roguelite;
using UnityEngine.TestTools;

namespace Rootbound.Tests
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ProgressIsolationAttribute : NUnitAttribute, IOuterUnityTestAction
    {
        private string _path;

        public IEnumerator BeforeTest(ITest test)
        {
            _path = Path.Combine(Path.GetTempPath(), "rootbound-progress-tests-" + Guid.NewGuid().ToString("N") + ".json");
            MetaProgressionService.SetSavePathOverride(_path);
            yield break;
        }

        public IEnumerator AfterTest(ITest test)
        {
            MetaProgressionService.SetSavePathOverride(null);
            if (File.Exists(_path)) File.Delete(_path);
            if (File.Exists(_path + ".tmp")) File.Delete(_path + ".tmp");
            yield break;
        }
    }
}
