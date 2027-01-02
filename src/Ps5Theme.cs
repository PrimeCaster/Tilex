using System;
using System.Windows;
using System.Windows.Markup;

namespace Tilex
{
    /// <summary>
    /// Light, airy PS5-inspired frosted pearl-white & icy-blue WPF control templates.
    /// </summary>
    public static class Ps5Theme
    {
        private static ResourceDictionary _dict;

        public static ResourceDictionary GetDictionary()
        {
            if (_dict != null) return _dict;

            const string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>

  <!-- Light Frosted Pill Button (Secondary) -->
  <Style x:Key='Ps5GlassButton' TargetType='Button'>
    <Setter Property='Foreground' Value='#0F172A'/>
    <Setter Property='Background' Value='#EBFFFFFF'/>
    <Setter Property='BorderBrush' Value='#CBD5E1'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='14,7'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd'
                  Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}'
                  BorderThickness='{TemplateBinding BorderThickness}'
                  CornerRadius='16'
                  Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#EFF6FF'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#60A5FA'/>
              <Setter Property='Foreground' Value='#0052CC'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#DBEAFE'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter TargetName='bd' Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Primary PlayStation Blue Pill Button -->
  <Style x:Key='Ps5PrimaryButton' TargetType='Button'>
    <Setter Property='Foreground' Value='#FFFFFF'/>
    <Setter Property='BorderBrush' Value='#0070FF'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='Padding' Value='24,9'/>
    <Setter Property='FontSize' Value='13.5'/>
    <Setter Property='FontWeight' Value='Bold'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Background'>
      <Setter.Value>
        <LinearGradientBrush StartPoint='0,0' EndPoint='1,1'>
          <GradientStop Color='#0070FF' Offset='0'/>
          <GradientStop Color='#2563EB' Offset='1'/>
        </LinearGradientBrush>
      </Setter.Value>
    </Setter>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd'
                  Background='{TemplateBinding Background}'
                  CornerRadius='20'
                  Padding='{TemplateBinding Padding}'>
            <Border.Effect>
              <DropShadowEffect Color='#0070FF' BlurRadius='18' ShadowDepth='4' Opacity='0.30'/>
            </Border.Effect>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Opacity' Value='0.92'/>
              <Setter TargetName='bd' Property='Effect'>
                <Setter.Value>
                  <DropShadowEffect Color='#0070FF' BlurRadius='24' ShadowDepth='5' Opacity='0.42'/>
                </Setter.Value>
              </Setter>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Opacity' Value='0.82'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Soft Light Danger Pill Button -->
  <Style x:Key='Ps5DangerButton' TargetType='Button'>
    <Setter Property='Foreground' Value='#B91C1C'/>
    <Setter Property='Background' Value='#FEF2F2'/>
    <Setter Property='BorderBrush' Value='#FECACA'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='Padding' Value='14,7'/>
    <Setter Property='FontSize' Value='12.5'/>
    <Setter Property='FontWeight' Value='SemiBold'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd'
                  Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}'
                  BorderThickness='{TemplateBinding BorderThickness}'
                  CornerRadius='16'
                  Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#FEE2E2'/>
              <Setter TargetName='bd' Property='BorderBrush' Value='#F87171'/>
              <Setter Property='Foreground' Value='#991B1B'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#FECACA'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Circular Window Chrome Button (-, X) -->
  <Style x:Key='Ps5ChromeButton' TargetType='Button'>
    <Setter Property='Width' Value='30'/>
    <Setter Property='Height' Value='30'/>
    <Setter Property='Foreground' Value='#475569'/>
    <Setter Property='Background' Value='#E2E8F0'/>
    <Setter Property='BorderThickness' Value='0'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='15'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#CBD5E1'/>
              <Setter Property='Foreground' Value='#0F172A'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#94A3B8'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Ps5ChromeCloseButton' TargetType='Button' BasedOn='{StaticResource Ps5ChromeButton}'>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='bd' Background='{TemplateBinding Background}' CornerRadius='15'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#EF4444'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
            <Trigger Property='IsPressed' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#DC2626'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Minimal Light Rounded TextBox -->
  <Style x:Key='Ps5TextBox' TargetType='TextBox'>
    <Setter Property='Foreground' Value='#0F172A'/>
    <Setter Property='Background' Value='#FFFFFF'/>
    <Setter Property='BorderBrush' Value='#CBD5E1'/>
    <Setter Property='BorderThickness' Value='1'/>
    <Setter Property='CaretBrush' Value='#0070FF'/>
    <Setter Property='SelectionBrush' Value='#440070FF'/>
    <Setter Property='Padding' Value='11,0'/>
    <Setter Property='FontSize' Value='11.8'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border x:Name='bd'
                  Background='{TemplateBinding Background}'
                  BorderBrush='{TemplateBinding BorderBrush}'
                  BorderThickness='{TemplateBinding BorderThickness}'
                  CornerRadius='12'
                  Padding='{TemplateBinding Padding}'>
            <ScrollViewer x:Name='PART_ContentHost'
                          VerticalAlignment='Center'
                          VerticalContentAlignment='Center'
                          Margin='0'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#94A3B8'/>
            </Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'>
              <Setter TargetName='bd' Property='BorderBrush' Value='#0070FF'/>
              <Setter TargetName='bd' Property='Background' Value='#FFFFFF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Light PS5 Toggle Switch -->
  <Style x:Key='Ps5ToggleSwitch' TargetType='CheckBox'>
    <Setter Property='Foreground' Value='#1E293B'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='FontWeight' Value='Medium'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='VerticalContentAlignment' Value='Center'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='CheckBox'>
          <StackPanel Orientation='Horizontal' Background='Transparent'>
            <Grid Width='38' Height='21' VerticalAlignment='Center'>
              <Border x:Name='track'
                      Background='#CBD5E1'
                      BorderBrush='#B8C4D4'
                      BorderThickness='1'
                      CornerRadius='10.5'/>
              <Ellipse x:Name='thumb'
                       Width='15' Height='15'
                       Fill='#FFFFFF'
                       HorizontalAlignment='Left'
                       Margin='3,0,0,0'>
                <Ellipse.Effect>
                  <DropShadowEffect Color='#0F172A' BlurRadius='4' ShadowDepth='1' Opacity='0.18'/>
                </Ellipse.Effect>
              </Ellipse>
            </Grid>
            <ContentPresenter Margin='8,0,0,0' VerticalAlignment='Center' RecognizesAccessKey='True'/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='track' Property='Background' Value='#0070FF'/>
              <Setter TargetName='track' Property='BorderBrush' Value='#005FE0'/>
              <Setter TargetName='thumb' Property='HorizontalAlignment' Value='Right'/>
              <Setter TargetName='thumb' Property='Margin' Value='0,0,3,0'/>
            </Trigger>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='track' Property='BorderBrush' Value='#60A5FA'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Minimal Light PS5 Slider -->
  <Style x:Key='Ps5SliderThumb' TargetType='Thumb'>
    <Setter Property='Width' Value='16'/>
    <Setter Property='Height' Value='16'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Thumb'>
          <Ellipse x:Name='el' Fill='#FFFFFF' Stroke='#0070FF' StrokeThickness='2.5'>
            <Ellipse.Effect>
              <DropShadowEffect Color='#0070FF' BlurRadius='8' ShadowDepth='1' Opacity='0.28'/>
            </Ellipse.Effect>
          </Ellipse>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'>
              <Setter TargetName='el' Property='Fill' Value='#EFF6FF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Ps5Slider' TargetType='Slider'>
    <Setter Property='Height' Value='22'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Slider'>
          <Grid VerticalAlignment='Center'>
            <Border Height='4' CornerRadius='2' Background='#CBD5E1' VerticalAlignment='Center'/>
            <Track x:Name='PART_Track'>
              <Track.DecreaseRepeatButton>
                <RepeatButton Command='{x:Static Slider.DecreaseLarge}' Opacity='1'>
                  <RepeatButton.Template>
                    <ControlTemplate TargetType='RepeatButton'>
                      <Border Height='4' CornerRadius='2' Background='#0070FF' VerticalAlignment='Center'/>
                    </ControlTemplate>
                  </RepeatButton.Template>
                </RepeatButton>
              </Track.DecreaseRepeatButton>
              <Track.IncreaseRepeatButton>
                <RepeatButton Command='{x:Static Slider.IncreaseLarge}' Opacity='0'>
                  <RepeatButton.Template>
                    <ControlTemplate TargetType='RepeatButton'>
                      <Border Background='Transparent'/>
                    </ControlTemplate>
                  </RepeatButton.Template>
                </RepeatButton>
              </Track.IncreaseRepeatButton>
              <Track.Thumb>
                <Thumb Style='{StaticResource Ps5SliderThumb}'/>
              </Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Light Frosted PS5 ComboBox -->
  <ControlTemplate x:Key='Ps5ComboBoxToggle' TargetType='ToggleButton'>
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition/>
        <ColumnDefinition Width='30'/>
      </Grid.ColumnDefinitions>
      <Border x:Name='bd' Grid.ColumnSpan='2'
              Background='#FFFFFF'
              BorderBrush='#CBD5E1'
              BorderThickness='1'
              CornerRadius='12'/>
      <Path x:Name='arrow' Grid.Column='1'
            HorizontalAlignment='Center' VerticalAlignment='Center'
            Data='M 0 0 L 4.5 4.5 L 9 0'
            Stroke='#475569' StrokeThickness='1.7'
            StrokeStartLineCap='Round' StrokeEndLineCap='Round' StrokeLineJoin='Round'/>
    </Grid>
    <ControlTemplate.Triggers>
      <Trigger Property='IsMouseOver' Value='True'>
        <Setter TargetName='bd' Property='Background' Value='#F8FBFF'/>
        <Setter TargetName='bd' Property='BorderBrush' Value='#60A5FA'/>
        <Setter TargetName='arrow' Property='Stroke' Value='#0070FF'/>
      </Trigger>
      <Trigger Property='IsChecked' Value='True'>
        <Setter TargetName='bd' Property='BorderBrush' Value='#0070FF'/>
        <Setter TargetName='bd' Property='Background' Value='#F8FBFF'/>
      </Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>

  <Style x:Key='Ps5ComboBoxItem' TargetType='ComboBoxItem'>
    <Setter Property='Foreground' Value='#1E293B'/>
    <Setter Property='Padding' Value='10,7'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Cursor' Value='Hand'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBoxItem'>
          <Border x:Name='bd' Background='Transparent' CornerRadius='8' Margin='3,1' Padding='{TemplateBinding Padding}'>
            <ContentPresenter/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#E0F2FE'/>
              <Setter Property='Foreground' Value='#0369A1'/>
            </Trigger>
            <Trigger Property='IsSelected' Value='True'>
              <Setter TargetName='bd' Property='Background' Value='#0070FF'/>
              <Setter Property='Foreground' Value='#FFFFFF'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='Ps5ComboBox' TargetType='ComboBox'>
    <Setter Property='Foreground' Value='#0F172A'/>
    <Setter Property='FontSize' Value='12'/>
    <Setter Property='Height' Value='34'/>
    <Setter Property='ItemContainerStyle' Value='{StaticResource Ps5ComboBoxItem}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ComboBox'>
          <Grid>
            <ToggleButton x:Name='ToggleButton'
                          Template='{StaticResource Ps5ComboBoxToggle}'
                          Focusable='False'
                          ClickMode='Press'
                          IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}'/>
            <ContentPresenter x:Name='ContentSite'
                              IsHitTestVisible='False'
                              Content='{TemplateBinding SelectionBoxItem}'
                              ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}'
                              Margin='12,0,32,0'
                              VerticalAlignment='Center'
                              HorizontalAlignment='Left'/>
            <Popup x:Name='Popup'
                   Placement='Bottom'
                   IsOpen='{TemplateBinding IsDropDownOpen}'
                   AllowsTransparency='True'
                   Focusable='False'
                   PopupAnimation='Fade'>
              <Grid MinWidth='{TemplateBinding ActualWidth}' MaxHeight='280' Margin='0,4,0,8'>
                <Border Background='#FAFFFFFF'
                        BorderBrush='#CBD5E1'
                        BorderThickness='1'
                        CornerRadius='12'
                        Padding='2'>
                  <Border.Effect>
                    <DropShadowEffect Color='#0F172A' BlurRadius='18' ShadowDepth='5' Opacity='0.18'/>
                  </Border.Effect>
                  <ScrollViewer VerticalScrollBarVisibility='Auto'>
                    <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Contained'/>
                  </ScrollViewer>
                </Border>
              </Grid>
            </Popup>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <!-- Minimal Thin Light ScrollBar -->
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='7'/>
    <Setter Property='MinWidth' Value='7'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Grid Background='Transparent' Margin='2,2,0,2'>
            <Track x:Name='PART_Track' IsDirectionReversed='True'>
              <Track.Thumb>
                <Thumb>
                  <Thumb.Template>
                    <ControlTemplate TargetType='Thumb'>
                      <Border x:Name='tb' Background='#CBD5E1' CornerRadius='3.5'/>
                      <ControlTemplate.Triggers>
                        <Trigger Property='IsMouseOver' Value='True'>
                          <Setter TargetName='tb' Property='Background' Value='#94A3B8'/>
                        </Trigger>
                      </ControlTemplate.Triggers>
                    </ControlTemplate>
                  </Thumb.Template>
                </Thumb>
              </Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

</ResourceDictionary>";

            _dict = (ResourceDictionary)XamlReader.Parse(xaml);
            return _dict;
        }
    }
}
