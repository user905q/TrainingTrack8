using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Unity.Profiling;
namespace TrainingTrack8
{
    public sealed class BurstPool : MonoBehaviour
    {
        private ObjectPool<PooledBurst> pool;
        private readonly List<PooledBurst> active = new List<PooledBurst>();
        private TrackSettings settings;
        private Material material;
        private AudioSource sound;
        private bool closing;
        private static readonly ProfilerMarker Marker = new ProfilerMarker("SSRIP8.Burst");
        public bool Ready { get; private set; }
        public bool DemoBusy { get; private set; }
        public bool UsePool { get; private set; } = true;
        public int Created { get; private set; }
        public int Active { get { return active.Count; } }
        public int Inactive { get { return pool == null ? 0 : pool.CountInactive; } }
        public event Action Changed;
        private void Awake()
        {
            settings = GameSession.Instance.Settings;
            material = Resources.Load<Material>("BurstMaterial");
            sound = gameObject.AddComponent<AudioSource>(); sound.playOnAwake = false;
            sound.clip = Resources.Load<AudioClip>("CollectTone");
            pool = new ObjectPool<PooledBurst>(CreateItem, null, item => item.ResetForPool(),
                item => Destroy(item.gameObject), true, settings.poolWarmup, settings.maxRetained);
            try { WarmUp(); Ready = true; } catch (Exception ex) { GameSession.Instance.Say(ex.Message); }
        }
        private PooledBurst CreateItem()
        {
            var go = new GameObject("Сигнал сбора"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.duration = settings.effectLifetime;
            main.startLifetime = settings.effectLifetime; main.startSpeed = 2f; // Разлёт: 2 м/с.
            main.startSize = 0.18f; // Размер частицы в метрах сцены.
            main.startColor = new Color(1f, 0.8f, 0.1f); main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            var burst = go.AddComponent<PooledBurst>(); burst.Configure(this); go.SetActive(false);
            Created++; return burst;
        }
        //public void WarmUp()
        //{
        //    // TODO WARMUP: получите все экземпляры, затем верните.
        //    Debug.Log("Реализуйте WarmUp по условию.");
        //}
        public void WarmUp()
        {
            // Создаем временный список для удержания объектов
            List<PooledBurst> warmupList = new List<PooledBurst>();

            // Получаем нужное количество объектов из пула
            for (int i = 0; i < settings.poolWarmup; i++)
            {
                warmupList.Add(pool.Get());
            }

            // Возвращаем их обратно в пул
            foreach (var item in warmupList)
            {
                pool.Release(item);
            }
        }

        //public void PlayAt(Vector3 position)
        //{
        //    // TODO PLAY: реализуйте метод по условию.
        //    GameSession.Instance.Say("Реализуйте PLAY по условию.");
        //}
        public void PlayAt(Vector3 position)
        {
            // Проверки готовности
            if (!Ready || closing || !GameSession.Instance.Data.effects) return;

            using (Marker.Auto())
            {
                // Получаем объект (из пула или создаем новый)
                PooledBurst item = UsePool ? pool.Get() : CreateItem();

                active.Add(item); // Запоминаем активный

                // Запускаем эффект (используем поле particlesPerBurst из TrackSettings)
                item.PlayAt(position, UsePool, settings.particlesPerBurst);

                // Воспроизводим звук (sound уже содержит клип, заданный в Awake)
                //if (sound != null)
                //    sound.Play();
                if (sound != null && !DemoBusy) // Если не идет сравнение
                    sound.PlayOneShot(sound.clip);
            }

            Changed?.Invoke();
        }

        //public void Complete(PooledBurst item,bool pooled)
        //{
        //    // TODO RETURN: реализуйте метод по условию.
        //    GameSession.Instance.Say("Реализуйте RETURN по условию.");
        //}
        public void Complete(PooledBurst item, bool pooled)
        {
            if (closing || item == null) return;

            // Удаляем из списка активных ДО возврата в пул
            if (!active.Remove(item)) return;

            if (pooled)
                pool.Release(item); // Возвращаем в пул
            else
                Destroy(item.gameObject); // Уничтожаем, если пул не использовался

            Changed?.Invoke();
        }

        public void StartComparison(bool pooled)
        {
            if (!Ready || DemoBusy || Active != 0) return;
            if (GameSession.Instance.Data != null && !GameSession.Instance.Data.effects)
            { GameSession.Instance.Say("Включите эффекты для сравнения."); return; }
            UsePool = pooled; pool.Clear(); Created = 0;
            if (UsePool) WarmUp(); DemoBusy = true; Changed?.Invoke(); StartCoroutine(CompareRoutine());
        }
        private IEnumerator CompareRoutine()
        {
            // 20 одинаковых групп по четыре, без искусственного времени измерения.
            for (int group = 0; group < 20; group++)
            {
                for (int i = 0; i < 4; i++) PlayAt(new Vector3(-3f + i * 2f, 1f, 0f));
                while (Active > 0) yield return null;
                yield return null;
            }
            DemoBusy = false; UsePool = true;
            GameSession.Instance.Say("Сравнение закончено. Создано экземпляров: " + Created); Changed?.Invoke();
        }
        private void OnDestroy() { closing = true; if (pool != null) pool.Dispose(); active.Clear(); }
    }
}
