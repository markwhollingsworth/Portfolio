window.initializeStarRating = function () {
    if (typeof $.fn.rating !== 'undefined') {
        $('[data-plugin-star-rating]').each(function () {
            var $this = $(this);
            var options = $this.data('plugin-options') || {};

            // Parse options if it's a string
            if (typeof options === 'string') {
                try {
                    options = JSON.parse(options.replace(/'/g, '"'));
                } catch (e) {
                    options = {};
                }
            }

            // Initialize the rating plugin
            $this.rating(options);
        });
    }
};

window.initializeAllPlugins = function () {
    window.initializeStarRating();
};