namespace HttpLib.Test;

public class JsonPlaceholderService
{
    private readonly HttpHelper _http;

    public JsonPlaceholderService(HttpHelper http)
    {
        _http = http;
    }

    // 获取所有用户
    public Task<IList<UserDto>> GetUsersAsync()
    {
        return _http.GetAsync<IList<UserDto>>("users");
    }

    // 获取某个用户
    public Task<UserDto> GetUserAsync(int id)
    {
        return _http.GetAsync<UserDto>($"users/{id}");
    }

    // 获取所有帖子
    public Task<IList<PostDto>> GetPostsAsync()
    {
        return _http.GetAsync<IList<PostDto>>("posts");
    }

    // 获取某个帖子的详情
    public Task<PostDto> GetPostAsync(int id)
    {
        return _http.GetAsync<PostDto>($"posts/{id}");
    }

    // 新建一个帖子
    public Task<PostDto> CreatePostAsync(PostDto post)
    {
        return _http.PostAsync<PostDto>("posts", post);
    }
}
