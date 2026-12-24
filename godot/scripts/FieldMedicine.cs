using System;
using System.Collections.Generic;
using Godot;
using static AshesOfOrder.IsoMath;

namespace AshesOfOrder;

/// <summary>İlk yardım emrinin denetim sonucu; HUD uyarısı bundan üretilir.</summary>
public enum MedkitCheck : byte { Ok, NoMedic, NoKit, Cooling, NoPatient }

/// <summary>
/// v0.21 açık dünya saha tıbbı: ilk yardım kiti ve ambulans tedavisi. Rastgelelik yoktur. Arena eski ambulans kurallarını
/// (<see cref="HealStation.UpdateHealing"/>) kullanır.
/// </summary>
public sealed partial class Battle
{
    public const float MedkitHeal = 50f;
    public const float MedkitSeconds = 2f;                          // can bu sürede dolar
    public const int MedkitCooldownTicks = 5 * SimulationClock.Hz;  // kiti kullanan askerin bekleme süresi
    public const float MedkitReach = 1.5f * T;                      // yanındaki takım arkadaşı

    public void UseMedkits() => GiveEach(ItemKind.Medkit, StartMedkits);

    private static bool Wounded(Soldier s) => s.Alive && s.MaxHp - s.Hp >= 1f;

    /// <summary>
    /// Emirdeki dışarıdaki askerlerin kendi kitleriyle kimi iyileştireceği. Önce yaralılar kendini; tam canlı olanlar 1,5 karo
    /// içindeki en yaralı arkadaşını (eşitlikte küçük kimlik). Tedavisi süren veya bu emirde seçilen kişi yeniden seçilmez.
    /// </summary>
    public MedkitCheck PlanMedkits(IReadOnlyCollection<int> ids, List<(Soldier Medic, Soldier Patient)> plan)
    {
        plan.Clear();
        var medics = new List<Soldier>();
        if (OpenWorld) foreach (var s in Soldiers) if (s.Alive && Contains(ids, s.Id)) medics.Add(s);
        if (medics.Count == 0) return MedkitCheck.NoMedic;
        medics.RemoveAll(s => s.Items[ItemKind.Medkit] == 0);
        if (medics.Count == 0) return MedkitCheck.NoKit;
        medics.RemoveAll(s => Tick < s.MedkitReadyTick);
        if (medics.Count == 0) return MedkitCheck.Cooling;
        medics.Sort((a, b) => a.Id.CompareTo(b.Id));

        foreach (var m in medics) if (Wounded(m) && m.TreatLeft <= 0f) plan.Add((m, m));
        foreach (var m in medics)
        {
            if (Wounded(m)) continue;
            Soldier? patient = null;
            foreach (var s in Soldiers)
            {
                if (s == m || !Wounded(s) || s.TreatLeft > 0f || plan.Exists(p => p.Patient == s)) continue;
                if (s.Position.DistanceTo(m.Position) > MedkitReach || !Map.ClearSight(m.Position, s.Position)) continue;
                if (patient == null || s.Hp < patient.Hp || (s.Hp == patient.Hp && s.Id < patient.Id)) patient = s;
            }
            if (patient != null) plan.Add((m, patient));
        }
        return plan.Count > 0 ? MedkitCheck.Ok : MedkitCheck.NoPatient;
    }

    internal bool UseMedkit(IReadOnlyCollection<int> ids)
    {
        var plan = new List<(Soldier Medic, Soldier Patient)>();
        if (PlanMedkits(ids, plan) != MedkitCheck.Ok) return false;
        foreach (var (medic, patient) in plan)
        {
            medic.Items[ItemKind.Medkit]--;
            medic.MedkitReadyTick = Tick + MedkitCooldownTicks;
            patient.TreatLeft = MedkitHeal;
            Events.Add(new BattleEvent(BattleEventKind.MedkitUsed, patient.Position, Vector2.Zero, patient.Id));
        }
        return true;
    }

    /// <summary>Kit tedavisi (araca binse de sürer) ve ambulans; açık dünyada her adım.</summary>
    private void UpdateMedicine(float dt)
    {
        foreach (var s in Soldiers) Treat(s);
        foreach (var v in Vehicles) foreach (var c in v.Crew) Treat(c);
        Heal.UpdateFieldHealing(dt, Soldiers);

        void Treat(Soldier s)
        {
            if (s.HealGlow > 0f) s.HealGlow = Mathf.Max(0f, s.HealGlow - dt);
            if (s.TreatLeft <= 0f) return;
            if (!s.Alive || s.Hp >= s.MaxHp) { s.TreatLeft = 0f; return; }
            float dose = Mathf.Min(MedkitHeal / MedkitSeconds * dt, s.TreatLeft);
            s.Hp = Mathf.Min(s.MaxHp, s.Hp + dose);
            s.TreatLeft -= dose;
            if (s.TreatLeft < 0.01f) s.TreatLeft = 0f;
            s.HealGlow = 0.35f;
        }
    }
}
