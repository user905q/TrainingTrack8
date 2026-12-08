using System;
namespace TrainingTrack8
{
    public static class SaveRules
    {
        public const int CurrentVersion=2, SlotCount=3, LevelCount=2;
        public static SaveData NewGame(float volume)
        {
            return new SaveData { version=CurrentVersion, unlocked=1,
                bestTimes=new float[LevelCount], volume=volume, effects=true,
                totalFinishes=0, savedUtc="" };
        }
        public static bool Finite(float x) { return !float.IsNaN(x) && !float.IsInfinity(x); }
        public static void CheckSlot(int slot)
        { if(slot<0 || slot>=SlotCount) throw new ArgumentOutOfRangeException(nameof(slot),"Выберите слот от 1 до 3."); }
        //public static void Validate(SaveData data)
        //{
        //    // TODO VALIDATE: реализуйте метод по условию.
        //    throw new NotImplementedException("Реализуйте VALIDATE по условию.");
        //}
        public static void Validate(SaveData data)
        {
            if (data == null) throw new ArgumentException("Сохранение отсутствует.");
            if (data.version != CurrentVersion) throw new ArgumentException($"Неверная версия сохранения: {data.version}. Ожидалась: {CurrentVersion}.");

            if (data.unlocked < 1 || data.unlocked > LevelCount)
                throw new ArgumentException("Неверный доступный уровень.");

            if (data.bestTimes == null || data.bestTimes.Length != LevelCount)
                throw new ArgumentException("Неверное количество рекордов.");

            foreach (float time in data.bestTimes)
            {
                if (!Finite(time) || time < 0f)
                    throw new ArgumentException("Рекорд содержит неверное время.");
            }

            if (!Finite(data.volume) || data.volume < 0f || data.volume > 1f)
                throw new ArgumentException("Громкость вне диапазона [0, 1].");

            if (data.totalFinishes < 0)
                throw new ArgumentException("Отрицательное число завершений.");
        }


        public static SaveData Copy(SaveData data)
        {
            Validate(data);
            return new SaveData { version=data.version, unlocked=data.unlocked,
                bestTimes=(float[])data.bestTimes.Clone(), volume=data.volume,
                effects=data.effects, totalFinishes=data.totalFinishes, savedUtc=data.savedUtc??"" };
        }
        public static void Record(SaveData data,int level,float seconds)
        {
            Validate(data);
            if(level<1 || level>LevelCount || level>data.unlocked) throw new ArgumentException("Недоступный уровень.");
            if(!Finite(seconds) || seconds<=0) throw new ArgumentException("Нужно положительное время финиша.");
            int count=checked(data.totalFinishes+1);
            int index=level-1;
            if(data.bestTimes[index]==0 || seconds<data.bestTimes[index]) data.bestTimes[index]=seconds;
            data.unlocked=Math.Max(data.unlocked,Math.Min(LevelCount,level+1));
            data.totalFinishes=count;
        }
    }
}
