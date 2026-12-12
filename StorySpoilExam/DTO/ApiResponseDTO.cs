using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace StorySpoilExam.DTO
{
    internal class ApiResponseDTO
    { 
        [JsonPropertyName("msg")]
        public string? Msg { get; set; }

        [JsonPropertyName("storyId")]
        public string? StoryId { get; set; }
    }
}
