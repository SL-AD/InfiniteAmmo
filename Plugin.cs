using System;
using System.Collections.Generic;
using System.Linq;
using Exiled.API.Enums;
using Exiled.API.Extensions;
using Exiled.API.Features;
using Exiled.API.Features.Pickups;
using Exiled.API.Interfaces;
using MEC;

namespace InfiniteAmmo
{
    public class Config : IConfig
    {
        public bool IsEnabled { get; set; } = true;
        public bool Debug { get; set; } = false;

        //每次给的子弹数量
        public ushort AmmoAmount { get; set; } = 120;

        //补给/清理间隔（单位:秒）默认 0.25/s一次
        public float Interval { get; set; } = 0.25f;
    }

    public class Plugin : Plugin<Config>
    {
        public override string Author => "B站AD-离线版 注意此插件完全开源 如果你是付费获取那么恭喜你被骗了";
        public override string Name => "InfiniteAmmo";
        public override string Prefix => "AD";
        public override Version Version => new Version(1, 1, 0);
        public override Version RequiredExiledVersion => new Version(9, 15, 2);

        //缓存除 None 外的所有弹药类型
        private static readonly AmmoType[] AmmoTypes = Enum.GetValues(typeof(AmmoType))
                                                           .Cast<AmmoType>()
                                                           .Where(t => t != AmmoType.None)
                                                           .ToArray();

        private CoroutineHandle _handle;

        //复用的缓冲列表
        private readonly List<Pickup> _pickupBuffer = new List<Pickup>(64);

        public override void OnEnabled()
        {
            if (Config.Interval <= 0f)
                Config.Interval = 0.25f;

            _handle = Timing.RunCoroutine(Tick());
            base.OnEnabled();
            Log.Info($"[无限子弹] v{Version} 已启用（间隔 {Config.Interval:0.###}s，每次补 {Config.AmmoAmount} 发）。");
        }

        public override void OnDisabled()
        {
            Timing.KillCoroutines(_handle);
            base.OnDisabled();
            Log.Info("[无限子弹] 已禁用。");
        }

        private IEnumerator<float> Tick()
        {
            var wait = Timing.WaitForSeconds(Config.Interval);

            while (true)
            {
                yield return wait;

                //给活着的玩家补满子弹
                foreach (Player player in Player.List)
                {
                    if (player == null || !player.IsAlive) continue;

                    foreach (AmmoType ammo in AmmoTypes)
                    {
                        if (player.GetAmmo(ammo) < Config.AmmoAmount)
                            player.SetAmmo(ammo, Config.AmmoAmount);
                    }
                }

                //清除所有掉落的弹药
                _pickupBuffer.Clear();
                foreach (Pickup pickup in Pickup.List)
                {
                    if (pickup != null && pickup.Type.IsAmmo())
                        _pickupBuffer.Add(pickup);
                }

                for (int i = 0; i < _pickupBuffer.Count; i++)
                    _pickupBuffer[i].Destroy();

                if (Config.Debug && _pickupBuffer.Count > 0)
                    Log.Debug($"[无限子弹_DEBUG] 清除了 {_pickupBuffer.Count} 个掉落弹药。");
            }
        }
    }
}
