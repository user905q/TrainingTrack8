using System;
using System.IO;
namespace TrainingTrack8
{
    public sealed class SlotStore
    {
        private readonly string folder;
        private readonly float initialVolume;
        public string Folder { get { return folder; } }
        public SlotStore(string folder,float initialVolume)
        {
            if(string.IsNullOrWhiteSpace(folder)) throw new ArgumentException("Не задана папка.");
            this.folder=folder; this.initialVolume=initialVolume;
        }
        public string PathFor(int slot)
        { SaveRules.CheckSlot(slot); return Path.Combine(folder,"slot_"+(slot+1)+".json"); }
        public bool Exists(int slot) { return File.Exists(PathFor(slot)); }
        //public SaveData Load(int slot)
        //{
        //    // TODO LOAD: реализуйте метод по условию.
        //    throw new NotImplementedException("Реализуйте LOAD по условию.");
        //}
        public SaveData Load(int slot)
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null; // Если файла нет - возвращаем null (слот пуст)

            string text = File.ReadAllText(path);
            return SaveCodec.Decode(text, initialVolume); // Декодируем и проверяем
        }

        //public void Save(int slot,SaveData data)
        //{
        //    // TODO SAVE: реализуйте метод по условию.
        //    throw new NotImplementedException("Реализуйте SAVE по условию.");
        //}
        public void Save(int slot, SaveData data)
        {
            string path = PathFor(slot);
            Directory.CreateDirectory(folder); // Создаем папку, если нет

            // Делаем независимую копию (снимок)
            SaveData snapshot = SaveRules.Copy(data);
            snapshot.savedUtc = DateTime.UtcNow.ToString("O"); // Ставим метку времени

            string text = SaveCodec.Encode(snapshot); // Кодируем в JSON
            string tempPath = path + ".tmp"; // Временный файл

            File.WriteAllText(tempPath, text); // Пишем во временный файл

            if (File.Exists(path))
                File.Replace(tempPath, path, null); // Атомарная замена, если файл уже есть
            else
                File.Move(tempPath, path); // Просто переносим, если файла не было
        }

        public void Delete(int slot)
        { string path=PathFor(slot); if(File.Exists(path)) File.Delete(path); }
    }
}
