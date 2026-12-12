using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace StorySpoilExam.DTO
{
    internal class StoryDTO
    {
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("url")]
        public string? Url { get; set; }
    }
}
