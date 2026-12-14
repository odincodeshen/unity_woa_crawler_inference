using System.Reflection;
using System.Runtime.InteropServices;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEngine;

namespace WoARobotics
{
    // Read only the selected agent. An inference device setting alone cannot identify the worker.
    public sealed class CrawlerPolicyInfo
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly FieldInfo Brain = typeof(Agent).GetField("m_Brain", Private);

        public string Model { get; }
        public string Architecture { get; } = RuntimeInformation.ProcessArchitecture.ToString();
        public string Backend { get; }
        public string Policy { get; }
        public int Observations { get; }
        public int Actions { get; }
        public int Joints { get; }

        public CrawlerPolicyInfo(CrawlerAgent agent)
        {
            var parameters = agent.GetComponent<BehaviorParameters>();
            var model = parameters.Model;
            Model = model ? model.name : "Missing";
            Observations = parameters.BrainParameters.VectorObservationSize;
            Actions = parameters.BrainParameters.ActionSpec.NumContinuousActions;
            Joints = agent.GetComponentsInChildren<ConfigurableJoint>().Length;

            // ML-Agents 4.2 keeps the worker private. Fail closed on an incompatible package.
            var brain = Brain?.GetValue(agent);
            Policy = brain?.GetType().FullName ?? "Unknown";
            var runner = brain?.GetType().GetField("m_ModelRunner", Private)?.GetValue(brain);
            var worker = runner?.GetType().GetField("m_Engine", Private)?.GetValue(runner);
            Backend = worker?.GetType().GetProperty("backendType")?.GetValue(worker)?.ToString() ?? "Unknown";
        }
    }
}
