mergeInto(LibraryManager.library, {
    WebLabReady: function () {
        if (window.onUnityReady) window.onUnityReady();
    },
    WebLabParameters: function (json) {
        if (!window.onUnityParameters) return;
        var data = JSON.parse(UTF8ToString(json));
        data.parameters.forEach(function (parameter) {
            if (parameter.type === "bool") {
                parameter.value = parameter.value === 1;
                parameter.defaultValue = parameter.defaultValue === 1;
                delete parameter.min;
                delete parameter.max;
                delete parameter.step;
            }
        });
        window.onUnityParameters(data);
    },
    WebLabParameterChanged: function (json) {
        if (!window.onUnityParameterChanged) return;
        var data = JSON.parse(UTF8ToString(json));
        if (data.type === "bool") data.value = data.value === 1;
        delete data.type;
        window.onUnityParameterChanged(data);
    },
    WebLabMetrics: function (json) {
        if (window.onUnityMetrics) window.onUnityMetrics(JSON.parse(UTF8ToString(json)));
    }
});
