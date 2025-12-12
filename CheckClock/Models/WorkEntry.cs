using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CheckClock.Models
{
    /// <summary>
    /// Модель записи о рабочем времени
    /// </summary>
    public class WorkEntry
    {
        /// <summary>
        /// Дата работы
        /// </summary>
        [Required]
        public DateTime Date { get; set; }

        /// <summary>
        /// Время начала работы
        /// </summary>
        [Required]
        [JsonConverter(typeof(TimeSpanJsonConverter))]
        public TimeSpan Start { get; set; }

        /// <summary>
        /// Время окончания работы
        /// </summary>
        [Required]
        [JsonConverter(typeof(TimeSpanJsonConverter))]
        public TimeSpan End { get; set; }

        /// <summary>
        /// Продолжительность работы (вычисляемое свойство)
        /// Если End < Start, считается что смена переходит через полночь
        /// </summary>
        [JsonIgnore]
        public TimeSpan Duration
        {
            get
            {
                if (End < Start)
                {
                    // Смена переходит через полночь: (24:00 - Start) + End
                    return TimeSpan.FromDays(1) - Start + End;
                }
                return End - Start;
            }
        }

        /// <summary>
        /// Указывает, является ли смена суточной (переходит через полночь)
        /// </summary>
        [JsonIgnore]
        public bool IsOvernight => End < Start;

        /// <summary>
        /// Вычисляет количество ночных часов в смене
        /// Требует настройки NightStart и NightEnd из конфигурации
        /// </summary>
        public TimeSpan CalculateNightHours(TimeSpan nightStart, TimeSpan nightEnd)
        {
            if (!IsOvernight)
            {
                // Обычная смена - проверяем пересечение с ночным временем (22:00-06:00)
                TimeSpan nightHours = TimeSpan.Zero;
                
                // Ночное время переходит через полночь, поэтому проверяем две части
                // Первая часть: от nightStart (22:00) до полуночи
                if (Start < TimeSpan.FromDays(1) && End > nightStart)
                {
                    var nightStartInShift = Start > nightStart ? Start : nightStart;
                    var nightEndInShift = End < TimeSpan.FromDays(1) ? End : TimeSpan.FromDays(1);
                    if (nightStartInShift < nightEndInShift)
                    {
                        nightHours += nightEndInShift - nightStartInShift;
                    }
                }
                
                // Вторая часть: от полуночи до nightEnd (06:00)
                if (Start < nightEnd && End > TimeSpan.Zero)
                {
                    var nightStartInShift = Start > TimeSpan.Zero ? Start : TimeSpan.Zero;
                    var nightEndInShift = End < nightEnd ? End : nightEnd;
                    if (nightStartInShift < nightEndInShift)
                    {
                        nightHours += nightEndInShift - nightStartInShift;
                    }
                }
                
                return nightHours;
            }
            else
            {
                // Суточная смена - считаем ночные часы в обеих частях
                TimeSpan nightHours = TimeSpan.Zero;
                
                // Первая часть: от Start до полуночи
                if (Start <= nightStart)
                {
                    // Начало смены до начала ночи - считаем от начала ночи до полуночи
                    nightHours += TimeSpan.FromDays(1) - nightStart;
                }
                else if (Start < nightEnd)
                {
                    // Начало смены в ночное время - считаем от начала смены до полуночи
                    nightHours += TimeSpan.FromDays(1) - Start;
                }
                
                // Вторая часть: от полуночи до End
                if (End >= nightEnd)
                {
                    // Окончание смены после окончания ночи - считаем от полуночи до окончания ночи
                    nightHours += nightEnd;
                }
                else if (End > nightStart)
                {
                    // Окончание смены в ночное время - считаем от полуночи до окончания смены
                    nightHours += End;
                }
                
                return nightHours;
            }
        }

        /// <summary>
        /// Комментарий к записи (для будущего расширения функционала)
        /// </summary>
        public string? Note { get; set; }

        /// <summary>
        /// Категория записи (по умолчанию "Дежурство")
        /// </summary>
        public string Category { get; set; } = "Дежурство";

        /// <summary>
        /// Уникальный идентификатор записи (для обновления/удаления)
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Идентификатор пользователя, которому принадлежит запись
        /// </summary>
        public Guid UserId { get; set; }
    }

    /// <summary>
    /// Конвертер для сериализации TimeSpan в JSON
    /// </summary>
    public class TimeSpanJsonConverter : JsonConverter<TimeSpan>
    {
        public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();
            return TimeSpan.Parse(value ?? "00:00:00");
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString(@"hh\:mm\:ss"));
        }
    }
}

