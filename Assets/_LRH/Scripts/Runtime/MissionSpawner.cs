using System.Collections.Generic;
using LRH.Core;
using UnityEngine;

namespace LRH.Runtime
{
    // Physical layout is separate from campaign rules and the director's lifecycle.
    internal sealed class MissionSpawner
    {
        public ShipActor Player { get; private set; }
        public ShipActor Convoy { get; private set; }
        public List<ShipActor> Hostiles { get; } = new List<ShipActor>();

        public static MissionSpawner Spawn(GameRoot root, int number,
            EnemyFactory patrolFactory, EnemyFactory gunboatFactory)
        {
            var scene = new MissionSpawner();
            scene.Player = ShipActor.Spawn(root, "huascar", "huascar", Faction.Player, new Vector2(-8, -1));
            if (number == 1)
                scene.Hostiles.Add(patrolFactory.Create(root, "patrol", new Vector2(5, 2), scene.Player));
            else if (number == 2)
            {
                scene.Convoy = ShipActor.Spawn(root, "convoy", "convoy", Faction.Ally, new Vector2(-9, -4));
                scene.Convoy.transform.rotation = Quaternion.Euler(0, 0, -90);
                scene.Hostiles.Add(patrolFactory.Create(root, "patrol-2", new Vector2(1, -1), scene.Convoy));
                scene.Hostiles.Add(gunboatFactory.Create(root, "gunboat", new Vector2(8, -1), scene.Convoy));
            }
            else
            {
                scene.Hostiles.Add(ShipActor.Spawn(root, "battery1", "battery", Faction.Enemy,
                    new Vector2(34, 18), scene.Player, new ChaseStrategy()));
                scene.Hostiles.Add(ShipActor.Spawn(root, "battery2", "battery", Faction.Enemy,
                    new Vector2(32, -18), scene.Player, new ChaseStrategy()));
            }
            return scene;
        }
    }
}
