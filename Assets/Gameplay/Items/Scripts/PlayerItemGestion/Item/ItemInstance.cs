using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gameplay.Items
{
    public class ItemInstance
    {
        public SO_Item Data { get; }
        public List<IFirstAction> FirstActionList { get; }
        public List<ISecondAction> SecondActionList { get; }
        public List<IPassif> Passifs { get; }
        public Transform Anchor { get; private set; }
        
        public ulong InstanceId { get; private set; }
        
        public void SetInstanceId(ulong id)
        {
            InstanceId = id;
        }
        
        public ItemInstance(SO_Item data)
        {
            Data = data;
            FirstActionList = CloneAll(data.FirstActionList);
            SecondActionList = CloneAll(data.SecondActionList);
            Passifs = CloneAll(data.PassifList);
            
            InstanceId = ItemInstanceIdGenerator.Generate();

            foreach (var m in AllModules())
                m?.ResetState();
        }

        private ItemInstance(ItemInstance source)
        {
            Data = source.Data;
            InstanceId = source.InstanceId;
            
            FirstActionList = CloneAll(source.FirstActionList);
            SecondActionList = CloneAll(source.SecondActionList);
            Passifs = CloneAll(source.Passifs);
        }
        
        private static List<T> CloneAll<T>(IEnumerable<T> source) where T : class
        { 
            var list = new List<T>(); 
            if (source == null) return list;

            foreach (var m in source)
            {
                if (m == null) continue;

                if (m is ScriptableObject so)
                    list.Add(Object.Instantiate(so) as T);
                else if (m is IItemModule im)
                    list.Add(im.Clone() as T);
                else
                    list.Add(m);
            }

            return list;
        }

        public void Cleanup()
        {
            foreach (var m in AllModules())
                if (m is Object o && o != null)
                    Object.Destroy(o);
        }

        public int IndexOf(IItemModule module)
        {
            int i = 0; 
            foreach (var m in AllModules())
            {
                if (ReferenceEquals(m, module)) return i;
                i++;
            }

            return -1;
        }

        public IItemModule GetModule(int index)
        {
            if (index < 0) return null;

            int i = 0;
            foreach (var m in AllModules())
            {
                if (i == index) return m;
                i++;
            }

            return null;
        }

        public ItemModule[] GetAllModules()
        {
            List<ItemModule> list = new();

            foreach (var m in AllModules())
            {
                list.Add(m as ItemModule);
            }
            
            return list.ToArray();
        }

        public IEnumerable<IItemModule> AllModules()
        {
            foreach (var m in FirstActionList)
            {
                yield return m;
                if (m.Condition != null) yield return m.Condition;
            }

            foreach (var m in SecondActionList)
            {
                yield return m;
                if (m.Condition != null) yield return m.Condition;
            }

            foreach (var m in Passifs) yield return m;
        }
        
        public void CollectStates(List<ItemModuleState> into)
        {
            int i = 0;
            foreach (var m in AllModules())
            {
                if (m is IReplicatedModule r)
                    into.Add(new ItemModuleState { ModuleIndex = i, Value = r.GetState() });
                i++;
            }
        }

        public void ApplyState(ItemModuleState state)
        {
            if (GetModule(state.ModuleIndex) is IReplicatedModule r)
                r.SetState(state.Value);
        }
        
        public void SetAnchor(Transform anchor, ulong hostId)
        {
            Anchor = anchor;
            
            foreach (var m in AllModules())
            {
                if (m is IAnchorAware a) a.SetAnchor(anchor, hostId);
                if(m is IReplicatedModule r) r.SetCorrectVisual();
            }
        }

        public IItemModule GetModule(Type targetModule)
        {
            foreach (var m in AllModules())
            {
                if (m.GetType() == targetModule)
                {
                    return m;
                }
            }

            return null;
        }
    }
    
    public static class ItemInstanceIdGenerator
    {
        private static ulong _nextId = 1;

        public static ulong Generate()
        {
            return _nextId++;
        }
    }
}