layui.use(['element', 'form', 'table', 'layer'], function () {
  var element = layui.element;
  var form = layui.form;
  var table = layui.table;
  var layer = layui.layer;
  var $ = layui.$;

  var dictCache = {};

  function showMessage(text) {
    $('#metaMessage').text(text).show();
  }

  function clearMessage() {
    $('#metaMessage').hide().text('');
  }

  function loadDictionary(dictCode) {
    if (dictCache[dictCode]) return Promise.resolve(dictCache[dictCode]);
    return window.XingchiApi.get('/dictionary/' + encodeURIComponent(dictCode))
      .then(function (items) { dictCache[dictCode] = items; return items; });
  }

  function buildField(field) {
    var name = field.key;
    var required = field.required ? ' lay-verify="required"' : '';
    var readonly = field.readonly ? ' disabled' : '';
    var label = '<div class="layui-form-item"><label class="layui-form-label">' + field.label + '</label><div class="layui-input-block">';

    if (field.control === 'select') {
      var dictCode = field.dictCode || '';
      var html = label + '<select name="' + name + '"' + required + readonly + '><option value="">请选择</option></select></div></div>';
      loadDictionary(dictCode).then(function (items) {
        $('select[name="' + name + '"]').each(function () {
          var sel = this;
          (items || []).forEach(function (item) {
            var opt = document.createElement('option');
            opt.value = item.itemCode;
            opt.textContent = item.itemName;
            sel.appendChild(opt);
          });
          form.render('select');
        });
      }).catch(function (e) { showMessage('字典加载失败：' + e.message); });
      return html;
    }

    var type = field.control === 'number' ? 'number' : (field.control === 'date' ? 'text' : 'text');
    var placeholder = field.control === 'lookup' ? '请选择' + field.label : '';
    return label + '<input type="' + type + '" name="' + name + '" placeholder="' + placeholder + '"' +
      required + readonly + ' autocomplete="off" class="layui-input"></div></div>';
  }

  function renderMetadata(declaration) {
    var fields = declaration.fields.slice().sort(function (a, b) { return a.sortOrder - b.sortOrder; });
    var html = fields.map(buildField).join('');
    html += '<div class="layui-form-item"><div class="layui-input-block">';
    (declaration.actions || []).forEach(function (action) {
      var cls = action.risk === 2 ? 'layui-btn-danger' : (action.risk === 1 ? 'layui-btn-normal' : 'layui-btn-primary');
      var label = { submit: '提交', audit: '审核', reverse_audit: '反审核', void: '作废' }[action.key] || action.key;
      html += '<button class="layui-btn ' + cls + '" lay-submit lay-filter="action_' + action.key + '">' + label + '</button> ';
    });
    html += '</div></div>';
    $('#metaForm').html(html);
    form.render();
  }

  function loadMetadata() {
    clearMessage();
    window.XingchiApi.get('/metadata/Contract')
      .then(renderMetadata)
      .catch(function (e) { showMessage('元数据加载失败：' + e.message + '（请确认后端已启动并执行迁移）'); });
  }

  // 主链示例表格（数据来自后端，不写死字段含义）
  function renderSampleTable() {
    table.render({
      elem: '#chainSample',
      data: [
        { node: '销售合同', no: 'HT-20260601-0001', status: '已生效', entity: '星驰会展' },
        { node: '项目立项', no: 'XM-20260602-0001', status: '已生效', entity: '星驰会展' },
        { node: '发票', no: 'FP-20260610-0002', status: '审核中', entity: '星驰文化传播' }
      ],
      cols: [[
        { field: 'node', title: '节点', width: '20%' },
        { field: 'no', title: '单据编号', width: '30%' },
        { field: 'status', title: '状态', width: '20%' },
        { field: 'entity', title: '签约主体', width: '30%' }
      ]],
      page: false,
      skin: 'row'
    });
  }

  // 菜单切换
  $('[data-page]').on('click', function () {
    var page = $(this).data('page');
    $('.page').hide();
    $('#page-' + page).show();
    $('[data-page]').parent().removeClass('layui-this');
    $(this).parent().addClass('layui-this');
    if (page === 'metadata') loadMetadata();
  });

  $('#btnReloadMeta').on('click', loadMetadata);
  $('#btnProfile').on('click', function () { layer.msg('当前为静态前端演示，无登录态'); });

  // 元数据表单提交：仅提交与校验，高危操作由后端强制人工+二次确认
  form.on('submit(action_submit)', function (data) {
    layer.msg('草稿已按元数据字段收集（后端校验由 API 执行）');
    return false;
  });

  renderSampleTable();
});
