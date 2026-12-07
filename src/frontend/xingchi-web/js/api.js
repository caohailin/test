// 纯静态前端：不依赖 Node.js / 构建工具，直接用浏览器 fetch 调用 .NET API。
window.XingchiApi = {
  baseUrl: 'http://localhost:5080',

  async get(path) {
    const response = await fetch(this.baseUrl + path, {
      headers: { 'Accept': 'application/json' }
    });
    if (!response.ok) throw new Error('HTTP ' + response.status);
    const result = await response.json();
    if (result && result.success === false) throw new Error(result.message || '请求失败');
    return result.data !== undefined ? result.data : result;
  }
};
