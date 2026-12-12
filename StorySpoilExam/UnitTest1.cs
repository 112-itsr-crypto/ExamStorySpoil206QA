using RestSharp;
using RestSharp.Authenticators;
using StorySpoilExam.DTO;
using System.Net;
using System.Text.Json;

namespace StorySpoilExam
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";

        private static RestClient client;
        public static string? StoryId { get; private set; }

        [OneTimeSetUp]
        public async Task SetupAsync()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            string userName = Environment.GetEnvironmentVariable("STORYSPOIL_USERNAME")
                ?? throw new InvalidOperationException("Set the STORYSPOIL_USERNAME environment variable before running the tests.");
            string password = Environment.GetEnvironmentVariable("STORYSPOIL_PASSWORD")
                ?? throw new InvalidOperationException("Set the STORYSPOIL_PASSWORD environment variable before running the tests.");
            loginRequest.AddJsonBody(new
            {
                username = userName,
                password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
            string token = document.RootElement.GetProperty("accessToken").GetString()
                ?? throw new InvalidOperationException("Access token is missing from the authentication response.");
            Assert.That(token, Is.Not.Empty, "Access token is empty");


            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateStory_ReturnsCreatedResponseAndStoryId()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "New Story Spoiler",
                Description = "A newly created story spoiler.",
                Url = "https://example.com/new-story-spoiler.jpg"
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);
            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.StoryId, Is.Not.Null.And.Not.Empty);
            Assert.That(apiResponse.Msg, Is.EqualTo("Successfully created!"));

            StoryId = apiResponse.StoryId;
        }

        [Test, Order(2)]
        public async Task EditCreatedStory_ReturnsOkAndSuccessMessage()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "Create the story before attempting to edit it");

            var request = new RestRequest($"/api/Story/Edit/{StoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited Story Spoiler",
                Description = "The story spoiler has been updated.",
                Url = "https://example.com/edited-story-spoiler.jpg"
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);
            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.Msg, Does.Contain("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStories_ReturnsOkAndNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            using JsonDocument document = JsonDocument.Parse(response.Content!);
            Assert.That(document.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(document.RootElement.GetArrayLength(), Is.GreaterThan(0));
        }

        [Test, Order(4)]
        public async Task DeleteCreatedStory_ReturnsOkAndSuccessMessage()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "Create the story before attempting to delete it");

            var request = new RestRequest($"/api/Story/Delete/{StoryId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);
            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStoryWithoutRequiredFields_ReturnsBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Url = "https://example.com/incomplete-story.jpg"
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }

        [Test, Order(6)]
        public async Task EditNonExistingStory_ReturnsNotFoundAndNoSpoilersMessage()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "Create and delete a story before this test");

            var request = new RestRequest($"/api/Story/Edit/{StoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited Missing Story",
                Description = "This story should no longer exist.",
                Url = "https://example.com/missing-story.jpg"
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);
            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.Msg, Does.Contain("No spoilers"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ReturnsBadRequestAndFailureMessage()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "Create and delete a story before this test");

            var request = new RestRequest($"/api/Story/Delete/{StoryId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            ApiResponseDTO? apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);
            Assert.That(apiResponse, Is.Not.Null);
            Assert.That(apiResponse!.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
        }
    }
}
