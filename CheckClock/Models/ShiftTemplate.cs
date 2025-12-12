using System;
using System.ComponentModel.DataAnnotations;

namespace CheckClock.Models
{
    /// <summary>
    /// Модель шаблона смены
    /// </summary>
    public class ShiftTemplate
    {
        /// <summary>
        /// Уникальный идентификатор шаблона
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Название шаблона
        /// </summary>
        [Required]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Время начала смены
        /// </summary>
        [Required]
        public TimeSpan Start { get; set; }

        /// <summary>
        /// Время окончания смены
        /// </summary>
        [Required]
        public TimeSpan End { get; set; }

        /// <summary>
        /// Категория смены
        /// </summary>
        public string Category { get; set; } = "Дежурство";

        /// <summary>
        /// Указывает, является ли шаблон суточной сменой
        /// </summary>
        public bool IsOvernight => End < Start;

        /// <summary>
        /// Идентификатор пользователя, которому принадлежит шаблон
        /// </summary>
        public Guid UserId { get; set; }
    }
}

