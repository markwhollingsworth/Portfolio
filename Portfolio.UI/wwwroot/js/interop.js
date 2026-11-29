// Add at the top of the file to debug
//console.log('Interop.js loaded');

// Check if any code is auto-initializing search inputs
//$(document).ready(function() {
//    //console.log('Document ready - checking for search inputs');
//    $('.search-input input').each(function() {
//        //console.log('Found search input:', this);
//        // Log any event handlers
//        var events = $._data(this, 'events');
//        //console.log('Events attached:', events);
//    });
//});

var interop = interop || {};

window.interop = interop;

// Add this function to your interop.js file
window.downloadFile = function (url, filename) {
    // Create a temporary anchor element
    var link = document.createElement('a');
    link.href = url;
    link.download = filename || 'download';
    link.target = '_blank';

    // Trigger the download
    document.body.appendChild(link);
    link.click();

    // Clean up
    document.body.removeChild(link);

    //console.log('Download initiated:', filename);
};

// Initialize About page plugins
interop.initializeAboutPagePlugins = function() {
    try {
        //console.log('Initializing About page plugins...');
        
        // Check if theme is loaded
        if (typeof theme === 'undefined') {
            //console.error('Porto theme not loaded');
            return;
        }

        // ✅ Initialize Star Rating Plugin
        if (typeof $.fn.rating !== 'undefined') {
            $('[data-plugin-star-rating]').each(function() {
                var $this = $(this);
                var pluginOptions = $this.data('plugin-options');
                
                try {
                    var opts = pluginOptions ? theme.fn.getOptions(pluginOptions) : {};
                    $this.rating(opts);
                    //console.log('Star rating initialized');
                } catch (e) {
                    //console.log('Star rating initialization skipped:', e.message);
                }
            });
        } else if (typeof theme.PluginStarRating !== 'undefined') {
            // Fallback to Porto's star rating plugin
            $('[data-plugin-star-rating]').each(function() {
                var $this = $(this);
                theme.PluginStarRating.initialize($this);
            });
        } else {
            //console.log('Star rating plugin not available');
        }

        // ✅ Initialize Star Rating Plugin
        if (typeof $.fn.rating !== 'undefined') {
            $('[data-plugin-star-rating]').each(function() {
                var $this = $(this);
                var pluginOptions = $this.data('plugin-options');
                
                try {
                    var opts = pluginOptions ? theme.fn.getOptions(pluginOptions) : {};
                    $this.rating(opts);
                    //console.log('Star rating initialized');
                } catch (e) {
                    //console.log('Star rating initialization skipped:', e.message);
                }
            });
        } else if (typeof theme.PluginStarRating !== 'undefined') {
            // Fallback to Porto's star rating plugin
            $('[data-plugin-star-rating]').each(function() {
                var $this = $(this);
                theme.PluginStarRating.initialize($this);
            });
        } else {
            //console.log('Star rating plugin not available');
        }

        // ✅ Initialize Star Rating Plugin
        if (typeof $.fn.rating !== 'undefined') {
            $('[data-plugin-star-rating]').each(function() {
                var $this = $(this);
                var pluginOptions = $this.data('plugin-options');
                
                try {
                    var opts = pluginOptions ? theme.fn.getOptions(pluginOptions) : {};
                    $this.rating(opts);
                    //console.log('Star rating initialized');
                } catch (e) {
                    //console.log('Star rating initialization skipped:', e.message);
                }
            });
        } else if (typeof theme.PluginStarRating !== 'undefined') {
            // Fallback to Porto's star rating plugin
            $('[data-plugin-star-rating]').each(function() {
                var $this = $(this);
                theme.PluginStarRating.initialize($this);
            });
        } else {
            //console.log('Star rating plugin not available');
        }

            // Initialize Scroll Spy
        if (typeof theme.PluginScrollSpy !== 'undefined') {
            $('[data-plugin-scroll-spy]').each(function() {
                var $this = $(this);
                var pluginOptions = theme.fn.getOptions($this.data('plugin-options'));
                
                // Initialize the scroll spy
                theme.PluginScrollSpy.initialize($this, pluginOptions);
                
                //console.log('Scroll spy initialized with options:', pluginOptions);
            });
        } else {
            // Fallback: Use Bootstrap's ScrollSpy if Porto plugin not available
            //console.log('Using Bootstrap ScrollSpy fallback');
            
            var scrollSpyElement = document.querySelector('[data-plugin-scroll-spy]');
            if (scrollSpyElement) {
                var target = '.wrapper-spy';
                
                // Initialize Bootstrap 5 ScrollSpy
                if (typeof bootstrap !== 'undefined' && bootstrap.ScrollSpy) {
                    new bootstrap.ScrollSpy(document.body, {
                        target: target,
                        offset: 100
                    });
                    
                    //console.log('Bootstrap ScrollSpy initialized');
                }
            }
        }

        // Initialize hash navigation with active state
        $('[data-hash]').on('click', function(e) {
            e.preventDefault();
            var $this = $(this);
            var target = $this.attr('href');
            
            // Remove active class from all nav items
            $('#mainNav .nav-link').removeClass('active');
            
            // Add active class to clicked item
            $this.addClass('active');
            
            if (target && target !== '#') {
                // Smooth scroll to target
                var $target = $(target);
                if ($target.length) {
                    var offset = 100; // Adjust based on your header height
                    $('html, body').animate({
                        scrollTop: $target.offset().top - offset
                    }, 800, 'easeInOutExpo');
                }
            }
            
            return false;
        });

        // Update active nav on scroll
        $(window).on('scroll', function() {
            var scrollPos = $(window).scrollTop();
            
            $('#mainNav .nav-link').each(function() {
                var $this = $(this);
                var target = $this.attr('href');
                
                if (target && target.startsWith('#')) {
                    var $section = $(target);
                    
                    if ($section.length) {
                        var sectionTop = $section.offset().top - 150;
                        var sectionBottom = sectionTop + $section.outerHeight();
                        
                        if (scrollPos >= sectionTop && scrollPos < sectionBottom) {
                            $('#mainNav .nav-link').removeClass('active');
                            $this.addClass('active');
                        }
                    }
                }
            });
        });

        // Initialize header
        if (typeof theme.PluginHeader !== 'undefined') {
            $('[data-plugin-options]').each(function() {
                var $this = $(this);
                var opts = theme.fn.getOptions($this.data('plugin-options'));
                if ($this.attr('id') === 'header') {
                    theme.PluginHeader.initialize($this, opts);
                }
            });
        }

        // Initialize parallax
        if (typeof theme.PluginParallax !== 'undefined') {
            $('[data-plugin-parallax]').each(function() {
                var $this = $(this);
                var pluginOptions = theme.fn.getOptions($this.data('plugin-options'));
                $this.themePluginParallax(pluginOptions);
            });
        }

        // Initialize Owl Carousel
        if (typeof $.fn.owlCarousel !== 'undefined') {
            $('.owl-carousel').each(function() {
                var $this = $(this);
                var opts = theme.fn.getOptions($this.data('plugin-options'));
                $this.owlCarousel(opts);
            });
        }

        // Initialize lightbox (Magnific Popup)
        if (typeof $.fn.magnificPopup !== 'undefined') {
            $('.lightbox, [data-plugin-options*="lightbox"]').each(function() {
                var $this = $(this);
                var opts = $this.data('plugin-options') ? 
                    theme.fn.getOptions($this.data('plugin-options')) : 
                    {
                        delegate: 'a.lightbox-portfolio',
                        type: 'image',
                        gallery: { enabled: true }
                    };
                $this.magnificPopup(opts);
            });
        }

        // Initialize progress bars with appear animation
        if (typeof theme.PluginProgressBar !== 'undefined') {
            $('[data-appear-progress-animation]').each(function() {
                var $this = $(this);
                theme.PluginProgressBar.initialize($this);
            });
        }

        // Initialize isotope (for portfolio filtering)
        if (typeof $.fn.isotope !== 'undefined') {
            setTimeout(function() {
                var $sortDestination = $('.sort-destination');
                
                if ($sortDestination.length) {
                    $sortDestination.isotope({
                        itemSelector: '.isotope-item',
                        layoutMode: 'masonry'
                    });

                    // Portfolio filter clicks
                    $('.sort-source').on('click', 'li', function() {
                        var $this = $(this);
                        var filterValue = $this.attr('data-option-value');
                        
                        $this.parent().find('li').removeClass('active');
                        $this.addClass('active');
                        
                        $sortDestination.isotope({ filter: filterValue });
                        return false;
                    });
                    
                    //console.log('Isotope initialized');
                }
            }, 300);
        }

        // Initialize About Me "View More" button
        $('#aboutMeMore').hide();
        
        $('#aboutMeMoreBtn').on('click', function(e) {
            e.preventDefault();
            var $moreContent = $('#aboutMeMore');
            var $btn = $(this);
            
            if ($moreContent.is(':visible')) {
                $moreContent.slideUp(400);
                $btn.text('View More');
            } else {
                $moreContent.slideDown(400);
                $btn.text('View Less');
            }
        });

        // Trigger scroll event once to set initial active state
        $(window).trigger('scroll');

        console.log('About page plugins initialized successfully');
    } catch (error) {
        console.error('Error initializing About page plugins:', error);
    }
};

interop.loadZoomify = function (mapUrl) {
    try {
        // Check if Z (Zoomify) is available
        if (typeof Z === 'undefined') {
            //console.error('Zoomify library (Z) is not loaded');
            throw new Error('Zoomify library not loaded');
        }

        // Check if container exists
        var container = document.getElementById('mapContainer');
        if (!container) {
            //console.error('mapContainer element not found');
            throw new Error('mapContainer not found');
        }

        // Check dimensions
        var rect = container.getBoundingClientRect();
        if (rect.width === 0 || rect.height === 0) {
            //console.error('Container has no dimensions', rect);
            throw new Error('Container has no dimensions');
        }

        // Clear any existing content
        container.innerHTML = '';

        // Load the Zoomify viewer
        //console.log('Loading Zoomify with dimensions:', rect.width, 'x', rect.height);
        Z.showImage("mapContainer", mapUrl);

        console.log('Zoomify map loaded successfully:', mapUrl);
    } catch (error) {
        //console.error('Error in loadZoomify:', error);
        throw error;
    }
};

interop.loadCarousel = function() {
    $('.carousel').carousel();
}

interop.isNumber = function (event) {
    return (event.charCode != 8 && event.charCode == 0 || (event.charCode >= 48 && event.charCode <= 57))
}

interop.initDatepicker = function(format, minimumDate, maximumDate) {
	$(() => {
		$(".datepicker").datepicker({
			format: format,
			minDate: minimumDate,
			maxDate: maximumDate
		});
	});
}

window.initializeGallery = function () {
    // Initialize Magnific Popup for lightbox
    if (typeof $.fn.magnificPopup !== 'undefined') {
        $('.thumb-gallery-wrapper.lightbox').magnificPopup({
            delegate: 'a.shop-gallery',
            type: 'image',
            gallery: {
                enabled: true
            },
            mainClass: 'mfp-with-zoom',
            zoom: {
                enabled: true,
                duration: 300
            }
        });
    }

    // Initialize Owl Carousel for gallery detail
    if (typeof $.fn.owlCarousel !== 'undefined') {
        $('.thumb-gallery-detail').owlCarousel({
            items: 1,
            margin: 10,
            nav: true,
            dots: false,
            loop: false,
            navText: ['','']
        });

        // Initialize Owl Carousel for thumbnails
        $('.thumb-gallery-thumbs').owlCarousel({
            items: 4,
            margin: 10,
            nav: false,
            dots: false,
            loop: false,
            responsive: {
                0: { items: 3 },
                576: { items: 4 },
                768: { items: 5 }
            }
        });

        // Sync thumbnails with main gallery
        $('.thumb-gallery-thumbs .cur-pointer').click(function () {
            var index = $(this).parent().index();
            $('.thumb-gallery-detail').trigger('to.owl.carousel', [index, 300]);
        });
    }
};